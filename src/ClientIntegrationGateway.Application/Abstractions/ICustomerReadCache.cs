using ClientIntegrationGateway.Domain.Customers;

namespace ClientIntegrationGateway.Application.Abstractions;

public interface ICustomerReadCache
{
    Task<CachedCustomer?> GetCustomerAsync(
        CustomerId id,
        CancellationToken cancellationToken);

    Task SetCustomerAsync(
        Customer customer,
        CacheFreshness freshness,
        CancellationToken cancellationToken);

    Task<CachedCustomerCollection?> GetCustomersByStatusAsync(
        CustomerStatus status,
        CancellationToken cancellationToken);

    Task SetCustomersByStatusAsync(
        CustomerStatus status,
        IReadOnlyCollection<Customer> customers,
        CacheFreshness freshness,
        CancellationToken cancellationToken);

    Task RemoveCustomerAsync(
        CustomerId id,
        CancellationToken cancellationToken);

    Task RemoveCustomersByStatusAsync(
        CustomerStatus status,
        CancellationToken cancellationToken);
}

public sealed record CachedCustomer(
    Customer Customer,
    CacheFreshness Freshness);

public sealed record CachedCustomerCollection(
    IReadOnlyCollection<Customer> Customers,
    CacheFreshness Freshness);

public enum CacheFreshness
{
    Fresh = 1,
    Stale = 2
}