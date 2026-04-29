using ClientIntegrationGateway.Application.Abstractions;
using ClientIntegrationGateway.Application.Common;
using ClientIntegrationGateway.Domain.Customers;

namespace ClientIntegrationGateway.Application.Customers.UpsertCustomer;

public sealed class UpsertCustomerHandler
{
    private readonly ICustomerIntegrationClient _integrationClient;
    private readonly ICustomerReadCache _cache;

    public UpsertCustomerHandler(
        ICustomerIntegrationClient integrationClient,
        ICustomerReadCache cache)
    {
        _integrationClient = integrationClient;
        _cache = cache;
    }

    public async Task<ApplicationResult<CustomerWriteResult>> HandleAsync(
        UpsertCustomerCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var customer = Customer.Create(
            command.Id,
            command.FirstName,
            command.LastName,
            command.Email,
            command.Status);

        if (customer.IsFailure)
        {
            return ApplicationResult<CustomerWriteResult>.Failure(
                ApplicationError.Validation(
                    customer.ErrorCode!,
                    customer.ErrorMessage!));
        }

        var legacyResult = await _integrationClient.UpsertAsync(
            customer.Value!,
            cancellationToken);

        if (legacyResult.IsFailure)
        {
            return ApplicationResult<CustomerWriteResult>.Failure(legacyResult.Error!);
        }

        var savedCustomer = legacyResult.Value!;

        await _cache.SetCustomerAsync(
            savedCustomer,
            CacheFreshness.Fresh,
            cancellationToken);

        await _cache.RemoveCustomersByStatusAsync(
            CustomerStatus.Active,
            cancellationToken);

        await _cache.RemoveCustomersByStatusAsync(
            CustomerStatus.Inactive,
            cancellationToken);

        return ApplicationResult<CustomerWriteResult>.Success(
            new CustomerWriteResult(CustomerDto.FromDomain(savedCustomer)));
    }
}