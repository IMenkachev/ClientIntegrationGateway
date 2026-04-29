namespace ClientIntegrationGateway.Infrastructure.Legacy;

public sealed class LegacyCustomerOptions
{
    public const string SectionName = "LegacyCustomerApi";

    public string BaseUrl { get; init; } = string.Empty;

    public int TimeoutSeconds { get; init; } = 2;
}