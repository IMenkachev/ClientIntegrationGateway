using ClientIntegrationGateway.Domain.Customers;
using FluentAssertions;

namespace ClientIntegrationGateway.UnitTests.Domain.Customers;

public sealed class EmailAddressTests
{
    [Fact]
    public void Create_WithValidEmail_ShouldNormalizeAndReturnEmailAddress()
    {
        var result = EmailAddress.Create(" john@demo.com ");

        result.IsSuccess.Should().BeTrue();
        result.Value!.Value.Should().Be("john@demo.com");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-email")]
    public void Create_WithInvalidEmail_ShouldReturnFailure(string? email)
    {
        var result = EmailAddress.Create(email);

        result.IsFailure.Should().BeTrue();
    }
}