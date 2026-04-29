using ClientIntegrationGateway.Application.Abstractions;
using ClientIntegrationGateway.Application.Common;
using ClientIntegrationGateway.Domain.Customers;

namespace ClientIntegrationGateway.Application.Customers.GetCustomerById;

public sealed class GetCustomerByIdHandler
{
    private readonly ICustomerIntegrationClient _integrationClient;
    private readonly ICustomerReadCache _cache;

    public GetCustomerByIdHandler(
        ICustomerIntegrationClient integrationClient,
        ICustomerReadCache cache)
    {
        _integrationClient = integrationClient;
        _cache = cache;
    }

    public async Task<ApplicationResult<CustomerReadResult>> HandleAsync(
        GetCustomerByIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var customerId = CustomerId.Create(query.Id);

        if (customerId.IsFailure)
        {
            return ApplicationResult<CustomerReadResult>.Failure(
                ApplicationError.Validation(
                    customerId.ErrorCode!,
                    customerId.ErrorMessage!));
        }

        var legacyResult = await _integrationClient.GetByIdAsync(
            customerId.Value,
            cancellationToken);

        if (legacyResult.IsSuccess)
        {
            var customer = legacyResult.Value!;

            await _cache.SetCustomerAsync(
                customer,
                CacheFreshness.Fresh,
                cancellationToken);

            return ApplicationResult<CustomerReadResult>.Success(
                new CustomerReadResult(
                    CustomerDto.FromDomain(customer),
                    CustomerDataSource.Legacy));
        }

        if (legacyResult.Error!.Type == ErrorType.NotFound)
        {
            return ApplicationResult<CustomerReadResult>.Failure(legacyResult.Error);
        }

        var cachedCustomer = await _cache.GetCustomerAsync(
            customerId.Value,
            cancellationToken);

        if (cachedCustomer is not null)
        {
            return ApplicationResult<CustomerReadResult>.Success(
                new CustomerReadResult(
                    CustomerDto.FromDomain(cachedCustomer.Customer),
                    cachedCustomer.Freshness == CacheFreshness.Fresh
                        ? CustomerDataSource.CacheFresh
                        : CustomerDataSource.CacheStale));
        }

        return ApplicationResult<CustomerReadResult>.Failure(legacyResult.Error);
    }
}