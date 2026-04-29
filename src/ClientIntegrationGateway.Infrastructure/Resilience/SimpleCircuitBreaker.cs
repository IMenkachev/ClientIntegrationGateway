using ClientIntegrationGateway.Application.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClientIntegrationGateway.Infrastructure.Resilience;

internal sealed class SimpleCircuitBreaker
{
    private readonly LegacyResilienceOptions _options;
    private readonly ILogger<SimpleCircuitBreaker> _logger;
    private readonly object _gate = new();

    private int _failureCount;
    private DateTimeOffset? _openedUntil;

    public SimpleCircuitBreaker(
        IOptions<LegacyResilienceOptions> options,
        ILogger<SimpleCircuitBreaker> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public bool IsOpen(out ApplicationError error)
    {
        lock (_gate)
        {
            if (_openedUntil is null || DateTimeOffset.UtcNow >= _openedUntil.Value)
            {
                if (_openedUntil is not null)
                {
                    // The next request is allowed to probe the dependency after the break duration.
                    _logger.LogInformation("Legacy customer circuit breaker moved to half-open state.");
                }

                _openedUntil = null;
                error = null!;
                return false;
            }

            error = ApplicationError.ServiceUnavailable(
                "legacy.customer.circuit_open",
                "Legacy customer API is temporarily unavailable.");

            return true;
        }
    }

    public void RecordSuccess()
    {
        lock (_gate)
        {
            _failureCount = 0;
            _openedUntil = null;
        }
    }

    public void RecordFailure()
    {
        lock (_gate)
        {
            _failureCount++;

            if (_failureCount < _options.CircuitBreakerFailures)
            {
                return;
            }

            _openedUntil = DateTimeOffset.UtcNow.AddSeconds(_options.CircuitBreakerDurationSeconds);

            _logger.LogWarning(
                "Legacy customer circuit breaker opened for {DurationSeconds} seconds after {FailureCount} failures.",
                _options.CircuitBreakerDurationSeconds,
                _failureCount);
        }
    }
}