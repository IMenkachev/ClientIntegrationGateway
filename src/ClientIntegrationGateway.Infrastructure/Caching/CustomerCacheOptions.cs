namespace ClientIntegrationGateway.Infrastructure.Caching;

public sealed class CustomerCacheOptions
{
    public const string SectionName = "Cache";

    public int CustomerFreshTtlMinutes { get; init; } = 5;

    public int CustomerStaleTtlMinutes { get; init; } = 30;

    public int ActiveCustomersFreshTtlMinutes { get; init; } = 2;

    public int ActiveCustomersStaleTtlMinutes { get; init; } = 15;
}