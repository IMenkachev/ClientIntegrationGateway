using ClientIntegrationGateway.Application.Abstractions;
using ClientIntegrationGateway.Application.Common;
using ClientIntegrationGateway.Application.Customers;
using ClientIntegrationGateway.Application.Customers.GetCustomerById;
using ClientIntegrationGateway.Domain.Customers;
using ClientIntegrationGateway.UnitTests.TestDoubles;
using FluentAssertions;
using Moq;

namespace ClientIntegrationGateway.UnitTests.Application.Customers;

public sealed class GetCustomerByIdHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenLegacyReturnsCustomer_ShouldReturnCustomerAndCacheIt()
    {
        var customer = CustomerFactory.ActiveCustomer();

        var integrationClient = new Mock<ICustomerIntegrationClient>();
        integrationClient
            .Setup(client => client.GetByIdAsync(
                It.IsAny<CustomerId>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApplicationResult<Customer>.Success(customer));

        var cache = new InMemoryCustomerReadCache();

        var handler = new GetCustomerByIdHandler(
            integrationClient.Object,
            cache);

        var result = await handler.HandleAsync(
            new GetCustomerByIdQuery("1"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Customer.Id.Should().Be("1");
        result.Value.DataSource.Should().Be(CustomerDataSource.Legacy);

        var cached = await cache.GetCustomerAsync(
            new CustomerId("1"),
            CancellationToken.None);

        cached.Should().NotBeNull();
        cached!.Customer.Id.Value.Should().Be("1");
        cached.Freshness.Should().Be(CacheFreshness.Fresh);
    }

    [Fact]
    public async Task HandleAsync_WhenLegacyFailsAndCacheExists_ShouldReturnCachedCustomer()
    {
        var customer = CustomerFactory.ActiveCustomer();

        var integrationClient = new Mock<ICustomerIntegrationClient>();
        integrationClient
            .Setup(client => client.GetByIdAsync(
                It.IsAny<CustomerId>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApplicationResult<Customer>.Failure(
                ApplicationError.ServiceUnavailable(
                    "legacy.customer.unavailable",
                    "Legacy customer API is unavailable.")));

        var cache = new InMemoryCustomerReadCache();

        await cache.SetCustomerAsync(
            customer,
            CacheFreshness.Stale,
            CancellationToken.None);

        var handler = new GetCustomerByIdHandler(
            integrationClient.Object,
            cache);

        var result = await handler.HandleAsync(
            new GetCustomerByIdQuery("1"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Customer.Id.Should().Be("1");
        result.Value.DataSource.Should().Be(CustomerDataSource.CacheStale);
    }

    [Fact]
    public async Task HandleAsync_WhenLegacyReturnsNotFound_ShouldNotReturnCachedCustomer()
    {
        var customer = CustomerFactory.ActiveCustomer();

        var integrationClient = new Mock<ICustomerIntegrationClient>();
        integrationClient
            .Setup(client => client.GetByIdAsync(
                It.IsAny<CustomerId>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApplicationResult<Customer>.Failure(
                ApplicationError.NotFound(
                    "customer.not_found",
                    "Customer was not found.")));

        var cache = new InMemoryCustomerReadCache();

        await cache.SetCustomerAsync(
            customer,
            CacheFreshness.Stale,
            CancellationToken.None);

        var handler = new GetCustomerByIdHandler(
            integrationClient.Object,
            cache);

        var result = await handler.HandleAsync(
            new GetCustomerByIdQuery("1"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task HandleAsync_WithInvalidId_ShouldReturnValidationFailure()
    {
        var integrationClient = new Mock<ICustomerIntegrationClient>();
        var cache = new InMemoryCustomerReadCache();

        var handler = new GetCustomerByIdHandler(
            integrationClient.Object,
            cache);

        var result = await handler.HandleAsync(
            new GetCustomerByIdQuery(" "),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);

        integrationClient.Verify(
            client => client.GetByIdAsync(
                It.IsAny<CustomerId>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}