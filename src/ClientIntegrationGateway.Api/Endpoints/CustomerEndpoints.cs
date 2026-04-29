using ClientIntegrationGateway.Api.Contracts;
using ClientIntegrationGateway.Api.Errors;
using ClientIntegrationGateway.Application.Customers;
using ClientIntegrationGateway.Application.Customers.GetCustomerById;
using ClientIntegrationGateway.Application.Customers.GetCustomers;
using ClientIntegrationGateway.Application.Customers.UpsertCustomer;
using ClientIntegrationGateway.Domain.Customers;

namespace ClientIntegrationGateway.Api.Endpoints;

public static class CustomerEndpoints
{
    private const string DataSourceHeaderName = "X-Data-Source";

    public static IEndpointRouteBuilder MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app
            .MapGroup("/api/v1/customers")
            .WithTags("Customers");

        group
            .MapGet("/{id}", GetCustomerByIdAsync)
            .WithName("GetCustomerById")
            .Produces<CustomerResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        group
            .MapGet("/", GetCustomersAsync)
            .WithName("GetCustomers")
            .Produces<IReadOnlyCollection<CustomerResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        group
            .MapPut("/{id}", UpsertCustomerAsync)
            .WithName("UpsertCustomer")
            .Produces<CustomerResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        return app;
    }

    private static async Task<IResult> GetCustomerByIdAsync(
        string id,
        GetCustomerByIdHandler handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new GetCustomerByIdQuery(id),
            cancellationToken);

        if (result.IsFailure)
        {
            return ProblemDetailsMapper.ToProblemDetails(result.Error!, httpContext);
        }

        var readResult = result.Value!;

        AddDataSourceHeader(httpContext, readResult.DataSource);

        return Results.Ok(ToResponse(readResult.Customer));
    }

    private static async Task<IResult> GetCustomersAsync(
        string? status,
        GetCustomersHandler handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var parsedStatus = ParseStatus(status);

        if (parsedStatus is null)
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["status"] = ["Only 'active' and 'inactive' are supported."]
                });
        }

        var result = await handler.HandleAsync(
            new GetCustomersQuery(parsedStatus.Value),
            cancellationToken);

        if (result.IsFailure)
        {
            return ProblemDetailsMapper.ToProblemDetails(result.Error!, httpContext);
        }

        var readResult = result.Value!;

        AddDataSourceHeader(httpContext, readResult.DataSource);

        var response = readResult.Customers
            .Select(ToResponse)
            .ToArray();

        return Results.Ok(response);
    }

    private static async Task<IResult> UpsertCustomerAsync(
        string id,
        UpsertCustomerRequest request,
        UpsertCustomerHandler handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var result = await handler.HandleAsync(
            new UpsertCustomerCommand(
                id,
                request.FirstName,
                request.LastName,
                request.Email,
                ToDomainStatus(request.Status)),
            cancellationToken);

        if (result.IsFailure)
        {
            return ProblemDetailsMapper.ToProblemDetails(result.Error!, httpContext);
        }

        var response = ToResponse(result.Value!.Customer);

        // Important: writes always go through legacy, so this response is considered fresh.
        httpContext.Response.Headers[DataSourceHeaderName] = "legacy";

        return Results.Ok(response);
    }

    private static CustomerStatus? ParseStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            // Functional requirement asks for active customers. We default to active to keep the endpoint simple.
            return CustomerStatus.Active;
        }

        return status.Trim().ToLowerInvariant() switch
        {
            "active" => CustomerStatus.Active,
            "inactive" => CustomerStatus.Inactive,
            _ => null
        };
    }

    private static CustomerStatus ToDomainStatus(CustomerStatusContract status)
    {
        return status switch
        {
            CustomerStatusContract.Active => CustomerStatus.Active,
            CustomerStatusContract.Inactive => CustomerStatus.Inactive,
            _ => CustomerStatus.Inactive
        };
    }

    private static CustomerResponse ToResponse(CustomerDto customer)
    {
        return new CustomerResponse(
            customer.Id,
            customer.FirstName,
            customer.LastName,
            customer.Email,
            ToContractStatus(customer.Status));
    }

    private static CustomerStatusContract ToContractStatus(CustomerStatus status)
    {
        return status switch
        {
            CustomerStatus.Active => CustomerStatusContract.Active,
            CustomerStatus.Inactive => CustomerStatusContract.Inactive,
            _ => CustomerStatusContract.Inactive
        };
    }

    private static void AddDataSourceHeader(
        HttpContext httpContext,
        CustomerDataSource dataSource)
    {
        var value = dataSource switch
        {
            CustomerDataSource.Legacy => "legacy",
            CustomerDataSource.CacheFresh => "cache-fresh",
            CustomerDataSource.CacheStale => "cache-stale",
            _ => "unknown"
        };

        // Important: consumers can inspect whether data came from legacy or fallback cache
        // without coupling their JSON contract to infrastructure concerns.
        httpContext.Response.Headers[DataSourceHeaderName] = value;
    }
}