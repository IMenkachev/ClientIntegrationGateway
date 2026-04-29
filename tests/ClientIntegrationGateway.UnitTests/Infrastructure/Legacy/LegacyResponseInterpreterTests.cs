using System.Net;
using System.Text;
using ClientIntegrationGateway.Application.Common;
using ClientIntegrationGateway.Infrastructure.Legacy;
using FluentAssertions;

namespace ClientIntegrationGateway.UnitTests.Infrastructure.Legacy;

public sealed class LegacyResponseInterpreterTests
{
    [Fact]
    public async Task ReadSingleCustomerAsync_WithValidCustomer_ShouldReturnCustomer()
    {
        using var response = JsonResponse(
            HttpStatusCode.OK,
            """
            {
              "id": "1",
              "fname": "John",
              "lname": "Doe",
              "stat": 1,
              "mail": "john@demo.com"
            }
            """);

        var result = await LegacyResponseInterpreter.ReadSingleCustomerAsync(
            response,
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Customer!.Id.Value.Should().Be("1");
    }

    [Fact]
    public async Task ReadSingleCustomerAsync_WithEmbeddedNotFoundError_ShouldReturnNotFound()
    {
        using var response = JsonResponse(
            HttpStatusCode.OK,
            """
            { "error": "Customer not found" }
            """);

        var result = await LegacyResponseInterpreter.ReadSingleCustomerAsync(
            response,
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task ReadSingleCustomerAsync_WithHttp500_ShouldReturnBadGateway()
    {
        using var response = JsonResponse(
            HttpStatusCode.InternalServerError,
            """
            { "error": "Random failure" }
            """);

        var result = await LegacyResponseInterpreter.ReadSingleCustomerAsync(
            response,
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.BadGateway);
    }

    [Fact]
    public async Task ReadSingleCustomerAsync_WithInvalidJson_ShouldReturnBadGateway()
    {
        using var response = JsonResponse(
            HttpStatusCode.OK,
            """
            { invalid-json
            """);

        var result = await LegacyResponseInterpreter.ReadSingleCustomerAsync(
            response,
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.BadGateway);
        result.Error.Code.Should().Be("legacy.customer.invalid_json");
    }

    [Fact]
    public async Task ReadCustomerCollectionAsync_WithValidCollection_ShouldReturnCustomers()
    {
        using var response = JsonResponse(
            HttpStatusCode.OK,
            """
            [
              {
                "id": "1",
                "fname": "John",
                "lname": "Doe",
                "stat": 1,
                "mail": "john@demo.com"
              }
            ]
            """);

        var result = await LegacyResponseInterpreter.ReadCustomerCollectionAsync(
            response,
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Customers.Should().HaveCount(1);
    }

    private static HttpResponseMessage JsonResponse(
        HttpStatusCode statusCode,
        string body)
    {
        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(
                body,
                Encoding.UTF8,
                "application/json")
        };
    }
}