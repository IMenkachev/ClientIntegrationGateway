using ClientIntegrationGateway.Application.Abstractions;
using ClientIntegrationGateway.Domain.Customers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClientIntegrationGateway.Infrastructure.Caching;

internal sealed class MemoryCustomerReadCache : ICustomerReadCache
{
    private readonly IMemoryCache _cache;
    private readonly CustomerCacheOptions _options;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<MemoryCustomerReadCache> _logger;

    public MemoryCustomerReadCache(
        IMemoryCache cache,
        IOptions<CustomerCacheOptions> options,
        IDateTimeProvider dateTimeProvider,
        ILogger<MemoryCustomerReadCache> logger)
    {
        _cache = cache;
        _options = options.Value;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public Task<CachedCustomer?> GetCustomerAsync(
        CustomerId id,
        CancellationToken cancellationToken)
    {
        var key = CustomerKey(id);

        if (_cache.TryGetValue<CustomerCacheEntry>(key, out var entry) && entry is not null)
        {
            var customer = entry.ToCachedCustomer(_dateTimeProvider.UtcNow);

            _logger.LogInformation(
                "Customer cache hit for key {CacheKey} with freshness {Freshness}.",
                key,
                customer.Freshness);

            return Task.FromResult<CachedCustomer?>(customer);
        }

        _logger.LogInformation("Customer cache miss for key {CacheKey}.", key);
        return Task.FromResult<CachedCustomer?>(null);
    }

    public Task SetCustomerAsync(
        Customer customer,
        CacheFreshness freshness,
        CancellationToken cancellationToken)
    {
        var key = CustomerKey(customer.Id);
        var freshFor = TimeSpan.FromMinutes(_options.CustomerFreshTtlMinutes);
        var staleFor = TimeSpan.FromMinutes(_options.CustomerStaleTtlMinutes);
        var now = _dateTimeProvider.UtcNow;

        _cache.Set(
            key,
            new CustomerCacheEntry(
                customer,
                freshness == CacheFreshness.Fresh ? now.Add(freshFor) : now,
                now.Add(staleFor)),
            staleFor);

        _logger.LogInformation(
            "Stored customer in cache with key {CacheKey} and freshness {Freshness}.",
            key,
            freshness);

        return Task.CompletedTask;
    }

    public Task<CachedCustomerCollection?> GetCustomersByStatusAsync(
        CustomerStatus status,
        CancellationToken cancellationToken)
    {
        var key = CustomersByStatusKey(status);

        if (_cache.TryGetValue<CustomerCollectionCacheEntry>(key, out var entry) && entry is not null)
        {
            var customers = entry.ToCachedCustomerCollection(_dateTimeProvider.UtcNow);

            _logger.LogInformation(
                "Customer collection cache hit for key {CacheKey} with freshness {Freshness}.",
                key,
                customers.Freshness);

            return Task.FromResult<CachedCustomerCollection?>(customers);
        }

        _logger.LogInformation("Customer collection cache miss for key {CacheKey}.", key);
        return Task.FromResult<CachedCustomerCollection?>(null);
    }

    public Task SetCustomersByStatusAsync(
        CustomerStatus status,
        IReadOnlyCollection<Customer> customers,
        CacheFreshness freshness,
        CancellationToken cancellationToken)
    {
        var key = CustomersByStatusKey(status);

        var freshFor = TimeSpan.FromMinutes(_options.ActiveCustomersFreshTtlMinutes);
        var staleFor = TimeSpan.FromMinutes(_options.ActiveCustomersStaleTtlMinutes);
        var now = _dateTimeProvider.UtcNow;

        // Important: application layer already avoids caching suspicious empty active lists.
        _cache.Set(
            key,
            new CustomerCollectionCacheEntry(
                customers,
                freshness == CacheFreshness.Fresh ? now.Add(freshFor) : now,
                now.Add(staleFor)),
            staleFor);

        _logger.LogInformation(
            "Stored customer collection in cache with key {CacheKey}, count {Count}, freshness {Freshness}.",
            key,
            customers.Count,
            freshness);

        return Task.CompletedTask;
    }

    public Task RemoveCustomerAsync(
        CustomerId id,
        CancellationToken cancellationToken)
    {
        var key = CustomerKey(id);
        _cache.Remove(key);

        _logger.LogInformation("Removed customer cache entry with key {CacheKey}.", key);

        return Task.CompletedTask;
    }

    public Task RemoveCustomersByStatusAsync(
        CustomerStatus status,
        CancellationToken cancellationToken)
    {
        var key = CustomersByStatusKey(status);
        _cache.Remove(key);

        _logger.LogInformation("Removed customer collection cache entry with key {CacheKey}.", key);

        return Task.CompletedTask;
    }

    private static string CustomerKey(CustomerId id)
    {
        return $"customer:{id.Value}";
    }

    private static string CustomersByStatusKey(CustomerStatus status)
    {
        return $"customers:status:{status.ToString().ToLowerInvariant()}";
    }

    private sealed record CustomerCacheEntry(
        Customer Customer,
        DateTimeOffset FreshUntil,
        DateTimeOffset StaleUntil)
    {
        public CachedCustomer ToCachedCustomer(DateTimeOffset now)
        {
            return new CachedCustomer(
                Customer,
                now <= FreshUntil && now <= StaleUntil
                    ? CacheFreshness.Fresh
                    : CacheFreshness.Stale);
        }
    }

    private sealed record CustomerCollectionCacheEntry(
        IReadOnlyCollection<Customer> Customers,
        DateTimeOffset FreshUntil,
        DateTimeOffset StaleUntil)
    {
        public CachedCustomerCollection ToCachedCustomerCollection(DateTimeOffset now)
        {
            return new CachedCustomerCollection(
                Customers,
                now <= FreshUntil && now <= StaleUntil
                    ? CacheFreshness.Fresh
                    : CacheFreshness.Stale);
        }
    }
}
