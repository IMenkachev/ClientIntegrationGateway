namespace ClientIntegrationGateway.Infrastructure.Resilience;

public sealed class LegacyResilienceOptions
{
    public const string SectionName = "Resilience";

    public int RetryCount { get; init; } = 2;

    public int InitialDelayMilliseconds { get; init; } = 200;

    public int MaxDelayMilliseconds { get; init; } = 800;

    public int CircuitBreakerFailures { get; init; } = 5;

    public int CircuitBreakerDurationSeconds { get; init; } = 30;
}