using ClientIntegrationGateway.Application.Abstractions;
using ClientIntegrationGateway.Domain.Customers;
using ClientIntegrationGateway.Infrastructure.Caching;
using ClientIntegrationGateway.UnitTests.TestDoubles;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ClientIntegrationGateway.UnitTests.Infrastructure.Caching;

public sealed class MemoryCustomerReadCacheTests
{
    [Fact]
    public async Task GetCustomerAsync_AfterFreshWindowBeforeStaleExpiry_ShouldReturnStaleCustomer()
    {
        var clock = new MutableDateTimeProvider(DateTimeOffset.UtcNow);
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var cache = CreateCache(memoryCache, clock);
        var customer = CustomerFactory.ActiveCustomer();

        await cache.SetCustomerAsync(
            customer,
            CacheFreshness.Fresh,
            CancellationToken.None);

        clock.UtcNow = clock.UtcNow.AddMinutes(6);

        var cached = await cache.GetCustomerAsync(
            customer.Id,
            CancellationToken.None);

        cached.Should().NotBeNull();
        cached!.Freshness.Should().Be(CacheFreshness.Stale);
        cached.Customer.Id.Should().Be(customer.Id);
    }

    [Fact]
    public async Task GetCustomersByStatusAsync_AfterFreshWindowBeforeStaleExpiry_ShouldReturnStaleCollection()
    {
        var clock = new MutableDateTimeProvider(DateTimeOffset.UtcNow);
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var cache = CreateCache(memoryCache, clock);
        var customers = new[]
        {
            CustomerFactory.ActiveCustomer()
        };

        await cache.SetCustomersByStatusAsync(
            CustomerStatus.Active,
            customers,
            CacheFreshness.Fresh,
            CancellationToken.None);

        clock.UtcNow = clock.UtcNow.AddMinutes(3);

        var cached = await cache.GetCustomersByStatusAsync(
            CustomerStatus.Active,
            CancellationToken.None);

        cached.Should().NotBeNull();
        cached!.Freshness.Should().Be(CacheFreshness.Stale);
        cached.Customers.Should().ContainSingle();
    }

    private static MemoryCustomerReadCache CreateCache(
        IMemoryCache memoryCache,
        IDateTimeProvider dateTimeProvider)
    {
        return new MemoryCustomerReadCache(
            memoryCache,
            Options.Create(new CustomerCacheOptions
            {
                CustomerFreshTtlMinutes = 5,
                CustomerStaleTtlMinutes = 30,
                ActiveCustomersFreshTtlMinutes = 2,
                ActiveCustomersStaleTtlMinutes = 15
            }),
            dateTimeProvider,
            NullLogger<MemoryCustomerReadCache>.Instance);
    }

    private sealed class MutableDateTimeProvider : IDateTimeProvider
    {
        public MutableDateTimeProvider(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; set; }
    }
}
