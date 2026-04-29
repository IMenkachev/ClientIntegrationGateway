using ClientIntegrationGateway.Application.Customers.GetCustomerById;
using ClientIntegrationGateway.Application.Customers.GetCustomers;
using ClientIntegrationGateway.Application.Customers.UpsertCustomer;

namespace ClientIntegrationGateway.Api.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationHandlers(this IServiceCollection services)
    {
        services.AddScoped<GetCustomerByIdHandler>();
        services.AddScoped<GetCustomersHandler>();
        services.AddScoped<UpsertCustomerHandler>();

        return services;
    }
}