using ClientIntegrationGateway.Application.Abstractions;
using ClientIntegrationGateway.Application.Common;
using ClientIntegrationGateway.Application.Customers.UpsertCustomer;
using ClientIntegrationGateway.Domain.Customers;
using ClientIntegrationGateway.UnitTests.TestDoubles;
using FluentAssertions;
using Moq;

namespace ClientIntegrationGateway.UnitTests.Application.Customers;

public sealed class UpsertCustomerHandlerTests
{
    [Fact]
    public async Task HandleAsync_WithValidCommand_ShouldCallLegacyAndUpdateCustomerCache()
    {
        var savedCustomer = CustomerFactory.ActiveCustomer();

        var integrationClient = new Mock<ICustomerIntegrationClient>();
        integrationClient
            .Setup(client => client.UpsertAsync(
                It.IsAny<Customer>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApplicationResult<Customer>.Success(savedCustomer));

        var cache = new InMemoryCustomerReadCache();

        var handler = new UpsertCustomerHandler(
            integrationClient.Object,
            cache);

        var result = await handler.HandleAsync(
            new UpsertCustomerCommand(
                "1",
                "John",
                "Doe",
                "john@demo.com",
                CustomerStatus.Active),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Customer.Id.Should().Be("1");

        integrationClient.Verify(
            client => client.UpsertAsync(
                It.Is<Customer>(customer => customer.Id.Value == "1"),
                It.IsAny<CancellationToken>()),
            Times.Once);

        var cached = await cache.GetCustomerAsync(
            new CustomerId("1"),
            CancellationToken.None);

        cached.Should().NotBeNull();
        cached!.Freshness.Should().Be(CacheFreshness.Fresh);
    }

    [Fact]
    public async Task HandleAsync_WithInvalidCommand_ShouldReturnValidationFailureAndNotCallLegacy()
    {
        var integrationClient = new Mock<ICustomerIntegrationClient>();
        var cache = new InMemoryCustomerReadCache();

        var handler = new UpsertCustomerHandler(
            integrationClient.Object,
            cache);

        var result = await handler.HandleAsync(
            new UpsertCustomerCommand(
                "1",
                "",
                "Doe",
                "john@demo.com",
                CustomerStatus.Active),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);

        integrationClient.Verify(
            client => client.UpsertAsync(
                It.IsAny<Customer>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenLegacyFails_ShouldReturnFailure()
    {
        var integrationClient = new Mock<ICustomerIntegrationClient>();
        integrationClient
            .Setup(client => client.UpsertAsync(
                It.IsAny<Customer>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApplicationResult<Customer>.Failure(
                ApplicationError.BadGateway(
                    "legacy.customer_save.invalid_payload",
                    "Legacy customer API returned an invalid saved customer payload.")));

        var cache = new InMemoryCustomerReadCache();

        var handler = new UpsertCustomerHandler(
            integrationClient.Object,
            cache);

        var result = await handler.HandleAsync(
            new UpsertCustomerCommand(
                "1",
                "John",
                "Doe",
                "john@demo.com",
                CustomerStatus.Active),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.BadGateway);
    }
}