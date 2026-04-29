using ClientIntegrationGateway.Application.Abstractions;
using ClientIntegrationGateway.Infrastructure.Caching;
using ClientIntegrationGateway.Infrastructure.Legacy;
using ClientIntegrationGateway.Infrastructure.Resilience;
using ClientIntegrationGateway.Infrastructure.Time;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ClientIntegrationGateway.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<LegacyCustomerOptions>()
            .Bind(configuration.GetSection(LegacyCustomerOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.BaseUrl), "LegacyCustomerApi:BaseUrl is required.")
            .Validate(options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _), "LegacyCustomerApi:BaseUrl must be an absolute URL.")
            .Validate(options => options.TimeoutSeconds > 0, "LegacyCustomerApi:TimeoutSeconds must be greater than zero.")
            .ValidateOnStart();

        services
            .AddOptions<LegacyResilienceOptions>()
            .Bind(configuration.GetSection(LegacyResilienceOptions.SectionName))
            .Validate(options => options.RetryCount >= 0, "Resilience:RetryCount must be zero or greater.")
            .Validate(options => options.CircuitBreakerFailures > 0, "Resilience:CircuitBreakerFailures must be greater than zero.")
            .ValidateOnStart();

        services
            .AddOptions<CustomerCacheOptions>()
            .Bind(configuration.GetSection(CustomerCacheOptions.SectionName))
            .Validate(options => options.CustomerFreshTtlMinutes > 0, "Cache:CustomerFreshTtlMinutes must be greater than zero.")
            .Validate(options => options.CustomerStaleTtlMinutes > 0, "Cache:CustomerStaleTtlMinutes must be greater than zero.")
            .Validate(options => options.CustomerStaleTtlMinutes >= options.CustomerFreshTtlMinutes, "Cache:CustomerStaleTtlMinutes must be greater than or equal to Cache:CustomerFreshTtlMinutes.")
            .Validate(options => options.ActiveCustomersFreshTtlMinutes > 0, "Cache:ActiveCustomersFreshTtlMinutes must be greater than zero.")
            .Validate(options => options.ActiveCustomersStaleTtlMinutes > 0, "Cache:ActiveCustomersStaleTtlMinutes must be greater than zero.")
            .Validate(options => options.ActiveCustomersStaleTtlMinutes >= options.ActiveCustomersFreshTtlMinutes, "Cache:ActiveCustomersStaleTtlMinutes must be greater than or equal to Cache:ActiveCustomersFreshTtlMinutes.")
            .ValidateOnStart();

        services.AddMemoryCache();

        services.AddSingleton<SimpleCircuitBreaker>();
        services.AddSingleton<LegacyResilienceExecutor>();

        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<ICustomerReadCache, MemoryCustomerReadCache>();

        services.AddHttpClient<ICustomerIntegrationClient, LegacyCustomerClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<LegacyCustomerOptions>>().Value;

            // BaseAddress keeps the legacy endpoint details isolated inside Infrastructure.
            httpClient.BaseAddress = new Uri(options.BaseUrl);
        });

        return services;
    }
}
