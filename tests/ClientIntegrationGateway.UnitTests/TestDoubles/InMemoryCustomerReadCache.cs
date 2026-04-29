using ClientIntegrationGateway.Application.Abstractions;
using ClientIntegrationGateway.Domain.Customers;

namespace ClientIntegrationGateway.UnitTests.TestDoubles;

internal sealed class InMemoryCustomerReadCache : ICustomerReadCache
{
    private readonly Dictionary<string, CachedCustomer> _customers = new();
    private readonly Dictionary<CustomerStatus, CachedCustomerCollection> _customersByStatus = new();

    public Task<CachedCustomer?> GetCustomerAsync(
        CustomerId id,
        CancellationToken cancellationToken)
    {
        _customers.TryGetValue(id.Value, out var customer);
        return Task.FromResult<CachedCustomer?>(customer);
    }

    public Task SetCustomerAsync(
        Customer customer,
        CacheFreshness freshness,
        CancellationToken cancellationToken)
    {
        _customers[customer.Id.Value] = new CachedCustomer(customer, freshness);
        return Task.CompletedTask;
    }

    public Task<CachedCustomerCollection?> GetCustomersByStatusAsync(
        CustomerStatus status,
        CancellationToken cancellationToken)
    {
        _customersByStatus.TryGetValue(status, out var customers);
        return Task.FromResult<CachedCustomerCollection?>(customers);
    }

    public Task SetCustomersByStatusAsync(
        CustomerStatus status,
        IReadOnlyCollection<Customer> customers,
        CacheFreshness freshness,
        CancellationToken cancellationToken)
    {
        _customersByStatus[status] = new CachedCustomerCollection(customers, freshness);
        return Task.CompletedTask;
    }

    public Task RemoveCustomerAsync(
        CustomerId id,
        CancellationToken cancellationToken)
    {
        _customers.Remove(id.Value);
        return Task.CompletedTask;
    }

    public Task RemoveCustomersByStatusAsync(
        CustomerStatus status,
        CancellationToken cancellationToken)
    {
        _customersByStatus.Remove(status);
        return Task.CompletedTask;
    }
}