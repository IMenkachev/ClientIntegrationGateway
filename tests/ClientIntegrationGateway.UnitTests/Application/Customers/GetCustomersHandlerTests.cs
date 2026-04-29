using ClientIntegrationGateway.Application.Abstractions;
using ClientIntegrationGateway.Application.Common;
using ClientIntegrationGateway.Application.Customers;
using ClientIntegrationGateway.Application.Customers.GetCustomers;
using ClientIntegrationGateway.Domain.Customers;
using ClientIntegrationGateway.UnitTests.TestDoubles;
using FluentAssertions;
using Moq;

namespace ClientIntegrationGateway.UnitTests.Application.Customers;

public sealed class GetCustomersHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenLegacyReturnsNonEmptyList_ShouldReturnAndCacheCustomers()
    {
        var customers = new[]
        {
            CustomerFactory.ActiveCustomer("1"),
            CustomerFactory.ActiveCustomer("2", "Jane", "Doe", "jane@demo.com")
        };

        var integrationClient = new Mock<ICustomerIntegrationClient>();
        integrationClient
            .Setup(client => client.GetByStatusAsync(
                CustomerStatus.Active,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApplicationResult<IReadOnlyCollection<Customer>>.Success(customers));

        var cache = new InMemoryCustomerReadCache();

        var handler = new GetCustomersHandler(
            integrationClient.Object,
            cache);

        var result = await handler.HandleAsync(
            new GetCustomersQuery(CustomerStatus.Active),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Customers.Should().HaveCount(2);
        result.Value.DataSource.Should().Be(CustomerDataSource.Legacy);

        var cached = await cache.GetCustomersByStatusAsync(
            CustomerStatus.Active,
            CancellationToken.None);

        cached.Should().NotBeNull();
        cached!.Customers.Should().HaveCount(2);
    }

    [Fact]
    public async Task HandleAsync_WhenLegacyReturnsEmptyList_ShouldNotCacheIt()
    {
        var integrationClient = new Mock<ICustomerIntegrationClient>();
        integrationClient
            .Setup(client => client.GetByStatusAsync(
                CustomerStatus.Active,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApplicationResult<IReadOnlyCollection<Customer>>.Success(Array.Empty<Customer>()));

        var cache = new InMemoryCustomerReadCache();

        var handler = new GetCustomersHandler(
            integrationClient.Object,
            cache);

        var result = await handler.HandleAsync(
            new GetCustomersQuery(CustomerStatus.Active),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Customers.Should().BeEmpty();

        var cached = await cache.GetCustomersByStatusAsync(
            CustomerStatus.Active,
            CancellationToken.None);

        cached.Should().BeNull();
    }

    [Fact]
    public async Task HandleAsync_WhenLegacyFailsAndCacheExists_ShouldReturnCachedCustomers()
    {
        var cachedCustomers = new[]
        {
            CustomerFactory.ActiveCustomer("1")
        };

        var integrationClient = new Mock<ICustomerIntegrationClient>();
        integrationClient
            .Setup(client => client.GetByStatusAsync(
                CustomerStatus.Active,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApplicationResult<IReadOnlyCollection<Customer>>.Failure(
                ApplicationError.ServiceUnavailable(
                    "legacy.customer.unavailable",
                    "Legacy customer API is unavailable.")));

        var cache = new InMemoryCustomerReadCache();

        await cache.SetCustomersByStatusAsync(
            CustomerStatus.Active,
            cachedCustomers,
            CacheFreshness.Stale,
            CancellationToken.None);

        var handler = new GetCustomersHandler(
            integrationClient.Object,
            cache);

        var result = await handler.HandleAsync(
            new GetCustomersQuery(CustomerStatus.Active),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Customers.Should().HaveCount(1);
        result.Value.DataSource.Should().Be(CustomerDataSource.CacheStale);
    }
}