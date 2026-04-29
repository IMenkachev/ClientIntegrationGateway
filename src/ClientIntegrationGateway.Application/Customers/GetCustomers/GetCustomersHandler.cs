using ClientIntegrationGateway.Application.Abstractions;
using ClientIntegrationGateway.Application.Common;

namespace ClientIntegrationGateway.Application.Customers.GetCustomers;

public sealed class GetCustomersHandler
{
    private readonly ICustomerIntegrationClient _integrationClient;
    private readonly ICustomerReadCache _cache;

    public GetCustomersHandler(
        ICustomerIntegrationClient integrationClient,
        ICustomerReadCache cache)
    {
        _integrationClient = integrationClient;
        _cache = cache;
    }

    public async Task<ApplicationResult<CustomersReadResult>> HandleAsync(
        GetCustomersQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var legacyResult = await _integrationClient.GetByStatusAsync(
            query.Status,
            cancellationToken);

        if (legacyResult.IsSuccess)
        {
            var customers = legacyResult.Value!;

            if (customers.Count > 0)
            {
                await _cache.SetCustomersByStatusAsync(
                    query.Status,
                    customers,
                    CacheFreshness.Fresh,
                    cancellationToken);
            }

            var response = customers
                .Select(CustomerDto.FromDomain)
                .ToArray();

            return ApplicationResult<CustomersReadResult>.Success(
                new CustomersReadResult(
                    response,
                    CustomerDataSource.Legacy));
        }

        var cachedCustomers = await _cache.GetCustomersByStatusAsync(
            query.Status,
            cancellationToken);

        if (cachedCustomers is not null)
        {
            var response = cachedCustomers.Customers
                .Select(CustomerDto.FromDomain)
                .ToArray();

            return ApplicationResult<CustomersReadResult>.Success(
                new CustomersReadResult(
                    response,
                    cachedCustomers.Freshness == CacheFreshness.Fresh
                        ? CustomerDataSource.CacheFresh
                        : CustomerDataSource.CacheStale));
        }

        return ApplicationResult<CustomersReadResult>.Failure(legacyResult.Error!);
    }
}

public sealed record CustomersReadResult(
    IReadOnlyCollection<CustomerDto> Customers,
    CustomerDataSource DataSource);