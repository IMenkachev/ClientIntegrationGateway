using ClientIntegrationGateway.Application.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClientIntegrationGateway.Infrastructure.Resilience;

internal sealed class LegacyResilienceExecutor
{
    private readonly LegacyResilienceOptions _options;
    private readonly SimpleCircuitBreaker _circuitBreaker;
    private readonly ILogger<LegacyResilienceExecutor> _logger;
    private readonly Random _jitter = new();

    public LegacyResilienceExecutor(
        IOptions<LegacyResilienceOptions> options,
        SimpleCircuitBreaker circuitBreaker,
        ILogger<LegacyResilienceExecutor> logger)
    {
        _options = options.Value;
        _circuitBreaker = circuitBreaker;
        _logger = logger;
    }

    public async Task<ResilienceResult<T>> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        Func<T, bool> isSuccess,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(isSuccess);

        if (_circuitBreaker.IsOpen(out var circuitOpenError))
        {
            return ResilienceResult<T>.Failure(circuitOpenError);
        }

        var maxAttempts = _options.RetryCount + 1;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                var result = await operation(cancellationToken);

                if (isSuccess(result))
                {
                    _circuitBreaker.RecordSuccess();
                    return ResilienceResult<T>.Success(result);
                }

                // Non-successful downstream responses still count as failures for the circuit breaker.
                _circuitBreaker.RecordFailure();

                if (attempt == maxAttempts)
                {
                    return ResilienceResult<T>.Success(result);
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                _circuitBreaker.RecordFailure();

                if (attempt == maxAttempts)
                {
                    return ResilienceResult<T>.Failure(
                        ApplicationError.Timeout(
                            "legacy.customer.timeout",
                            "Legacy customer API request timed out."));
                }

                _logger.LogWarning(
                    "Legacy customer API timed out. Retrying attempt {Attempt}/{MaxAttempts}.",
                    attempt,
                    maxAttempts);
            }
            catch (HttpRequestException exception)
            {
                _circuitBreaker.RecordFailure();

                if (attempt == maxAttempts)
                {
                    return ResilienceResult<T>.Failure(
                        ApplicationError.ServiceUnavailable(
                            "legacy.customer.unavailable",
                            "Legacy customer API is unavailable."));
                }

                _logger.LogWarning(
                    exception,
                    "Legacy customer API request failed. Retrying attempt {Attempt}/{MaxAttempts}.",
                    attempt,
                    maxAttempts);
            }

            await DelayBeforeRetryAsync(attempt, cancellationToken);
        }

        return ResilienceResult<T>.Failure(
            ApplicationError.ServiceUnavailable(
                "legacy.customer.unavailable",
                "Legacy customer API is unavailable."));
    }

    private async Task DelayBeforeRetryAsync(int attempt, CancellationToken cancellationToken)
    {
        var exponentialDelay = _options.InitialDelayMilliseconds * Math.Pow(2, attempt - 1);
        var cappedDelay = Math.Min(exponentialDelay, _options.MaxDelayMilliseconds);
        var jitter = _jitter.Next(0, 100);

        // Jitter prevents many gateway instances from retrying at exactly the same time.
        var delay = TimeSpan.FromMilliseconds(cappedDelay + jitter);

        await Task.Delay(delay, cancellationToken);
    }
}

internal sealed record ResilienceResult<T>
{
    private ResilienceResult(T? value, ApplicationError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public ApplicationError? Error { get; }

    public bool IsSuccess => Error is null;

    public static ResilienceResult<T> Success(T value)
    {
        return new ResilienceResult<T>(value, null);
    }

    public static ResilienceResult<T> Failure(ApplicationError error)
    {
        return new ResilienceResult<T>(default, error);
    }
}