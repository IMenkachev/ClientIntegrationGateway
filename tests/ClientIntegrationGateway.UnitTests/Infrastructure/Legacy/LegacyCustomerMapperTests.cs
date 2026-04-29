using ClientIntegrationGateway.Domain.Customers;
using ClientIntegrationGateway.Infrastructure.Legacy;
using ClientIntegrationGateway.UnitTests.TestDoubles;
using FluentAssertions;

namespace ClientIntegrationGateway.UnitTests.Infrastructure.Legacy;

public sealed class LegacyCustomerMapperTests
{
    [Fact]
    public void ToLegacy_ShouldMapDomainCustomerToLegacyDto()
    {
        var customer = CustomerFactory.ActiveCustomer();

        var legacy = LegacyCustomerMapper.ToLegacy(customer);

        legacy.Id.Should().Be("1");
        legacy.FirstName.Should().Be("John");
        legacy.LastName.Should().Be("Doe");
        legacy.Email.Should().Be("john@demo.com");
        legacy.Status.Should().Be(1);
    }

    [Fact]
    public void ToDomain_WithValidLegacyDto_ShouldReturnDomainCustomer()
    {
        var dto = new LegacyCustomerDto
        {
            Id = "1",
            FirstName = "John",
            LastName = "Doe",
            Email = "john@demo.com",
            Status = 1
        };

        var result = LegacyCustomerMapper.ToDomain(dto);

        result.IsSuccess.Should().BeTrue();
        result.Customer!.Id.Value.Should().Be("1");
        result.Customer.Status.Should().Be(CustomerStatus.Active);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(99)]
    public void ToDomain_WithInvalidStatus_ShouldReturnInvalidMapping(int? status)
    {
        var dto = new LegacyCustomerDto
        {
            Id = "1",
            FirstName = "John",
            LastName = "Doe",
            Email = "john@demo.com",
            Status = status
        };

        var result = LegacyCustomerMapper.ToDomain(dto);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void ToDomain_WithInvalidEmail_ShouldReturnInvalidMapping()
    {
        var dto = new LegacyCustomerDto
        {
            Id = "1",
            FirstName = "John",
            LastName = "Doe",
            Email = "not-an-email",
            Status = 1
        };

        var result = LegacyCustomerMapper.ToDomain(dto);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().NotBeNullOrWhiteSpace();
    }
}