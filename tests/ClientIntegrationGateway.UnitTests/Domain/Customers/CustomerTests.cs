using ClientIntegrationGateway.Domain.Customers;
using FluentAssertions;

namespace ClientIntegrationGateway.UnitTests.Domain.Customers;

public sealed class CustomerTests
{
    [Fact]
    public void Create_WithValidData_ShouldReturnCustomer()
    {
        var result = Customer.Create(
            "1",
            " John ",
            " Doe ",
            "john@demo.com",
            CustomerStatus.Active);

        result.IsSuccess.Should().BeTrue();

        result.Value!.Id.Value.Should().Be("1");
        result.Value.FirstName.Should().Be("John");
        result.Value.LastName.Should().Be("Doe");
        result.Value.Email.Value.Should().Be("john@demo.com");
        result.Value.Status.Should().Be(CustomerStatus.Active);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_WithMissingId_ShouldReturnValidationFailure(string? id)
    {
        var result = Customer.Create(
            id,
            "John",
            "Doe",
            "john@demo.com",
            CustomerStatus.Active);

        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be("customer.id.required");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_WithMissingFirstName_ShouldReturnValidationFailure(string? firstName)
    {
        var result = Customer.Create(
            "1",
            firstName,
            "Doe",
            "john@demo.com",
            CustomerStatus.Active);

        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be("customer.firstName.required");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_WithMissingLastName_ShouldReturnValidationFailure(string? lastName)
    {
        var result = Customer.Create(
            "1",
            "John",
            lastName,
            "john@demo.com",
            CustomerStatus.Active);

        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be("customer.lastName.required");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Create_WithInvalidEmail_ShouldReturnValidationFailure(string? email)
    {
        var result = Customer.Create(
            "1",
            "John",
            "Doe",
            email,
            CustomerStatus.Active);

        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().StartWith("customer.email.");
    }
}