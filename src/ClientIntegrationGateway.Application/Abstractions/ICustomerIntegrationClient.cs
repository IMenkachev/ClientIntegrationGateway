using ClientIntegrationGateway.Application.Common;
using ClientIntegrationGateway.Domain.Customers;

namespace ClientIntegrationGateway.Application.Abstractions;

public interface ICustomerIntegrationClient
{
    Task<ApplicationResult<Customer>> GetByIdAsync(
        CustomerId id,
        CancellationToken cancellationToken);

    Task<ApplicationResult<IReadOnlyCollection<Customer>>> GetByStatusAsync(
        CustomerStatus status,
        CancellationToken cancellationToken);

    Task<ApplicationResult<Customer>> UpsertAsync(
        Customer customer,
        CancellationToken cancellationToken);
}