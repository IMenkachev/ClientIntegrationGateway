using System.Text.Json;
using ClientIntegrationGateway.Application.Common;

namespace ClientIntegrationGateway.Infrastructure.Legacy;

internal static class LegacyResponseInterpreter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task<LegacySingleCustomerResponse> ReadSingleCustomerAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return LegacySingleCustomerResponse.Failure(
                ApplicationError.BadGateway(
                    "legacy.customer.http_error",
                    $"Legacy customer API returned HTTP {(int)response.StatusCode}."));
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return LegacySingleCustomerResponse.Failure(
                ApplicationError.BadGateway(
                    "legacy.customer.empty_response",
                    "Legacy customer API returned an empty response."));
        }

        if (ContainsLegacyError(body, out var legacyError))
        {
            if (legacyError.Contains("not found", StringComparison.OrdinalIgnoreCase))
            {
                return LegacySingleCustomerResponse.Failure(
                    ApplicationError.NotFound(
                        "customer.not_found",
                        "Customer was not found."));
            }

            return LegacySingleCustomerResponse.Failure(
                ApplicationError.BadGateway(
                    "legacy.customer.embedded_error",
                    "Legacy customer API returned an embedded error."));
        }

        try
        {
            var dto = JsonSerializer.Deserialize<LegacyCustomerDto>(body, JsonOptions);
            var mapping = LegacyCustomerMapper.ToDomain(dto);

            if (!mapping.IsSuccess)
            {
                return LegacySingleCustomerResponse.Failure(
                    ApplicationError.BadGateway(
                        "legacy.customer.invalid_payload",
                        mapping.Error ?? "Legacy customer API returned an invalid customer payload."));
            }

            return LegacySingleCustomerResponse.Success(mapping.Customer!);
        }
        catch (JsonException)
        {
            return LegacySingleCustomerResponse.Failure(
                ApplicationError.BadGateway(
                    "legacy.customer.invalid_json",
                    "Legacy customer API returned invalid JSON."));
        }
    }

    public static async Task<LegacyCustomerCollectionResponse> ReadCustomerCollectionAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return LegacyCustomerCollectionResponse.Failure(
                ApplicationError.BadGateway(
                    "legacy.customers.http_error",
                    $"Legacy customer API returned HTTP {(int)response.StatusCode}."));
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return LegacyCustomerCollectionResponse.Failure(
                ApplicationError.BadGateway(
                    "legacy.customers.empty_response",
                    "Legacy customer API returned an empty response."));
        }

        if (ContainsLegacyError(body, out _))
        {
            return LegacyCustomerCollectionResponse.Failure(
                ApplicationError.BadGateway(
                    "legacy.customers.embedded_error",
                    "Legacy customer API returned an embedded error."));
        }

        try
        {
            var dtos = JsonSerializer.Deserialize<IReadOnlyCollection<LegacyCustomerDto>>(body, JsonOptions);

            if (dtos is null)
            {
                return LegacyCustomerCollectionResponse.Failure(
                    ApplicationError.BadGateway(
                        "legacy.customers.invalid_payload",
                        "Legacy customer API returned an invalid customer collection."));
            }

            var customers = new List<Domain.Customers.Customer>();

            foreach (var dto in dtos)
            {
                var mapping = LegacyCustomerMapper.ToDomain(dto);

                if (!mapping.IsSuccess)
                {
                    return LegacyCustomerCollectionResponse.Failure(
                        ApplicationError.BadGateway(
                            "legacy.customers.invalid_payload",
                            mapping.Error ?? "Legacy customer API returned an invalid customer payload."));
                }

                customers.Add(mapping.Customer!);
            }

            return LegacyCustomerCollectionResponse.Success(customers);
        }
        catch (JsonException)
        {
            return LegacyCustomerCollectionResponse.Failure(
                ApplicationError.BadGateway(
                    "legacy.customers.invalid_json",
                    "Legacy customer API returned invalid JSON."));
        }
    }

    public static async Task<LegacySingleCustomerResponse> ReadSaveCustomerAsync(
    HttpResponseMessage response,
    Domain.Customers.Customer submittedCustomer,
    CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(submittedCustomer);

        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return LegacySingleCustomerResponse.Failure(
                ApplicationError.BadGateway(
                    "legacy.customer_save.http_error",
                    $"Legacy customer API returned HTTP {(int)response.StatusCode}."));
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            // Important: the legacy save endpoint does not provide a reliable response contract.
            // If the HTTP call succeeded and there is no embedded error, we treat the save as successful
            // and return the customer that the gateway submitted.
            return LegacySingleCustomerResponse.Success(submittedCustomer);
        }

        if (ContainsLegacyError(body, out _))
        {
            return LegacySingleCustomerResponse.Failure(
                ApplicationError.BadGateway(
                    "legacy.customer_save.embedded_error",
                    "Legacy customer API returned an embedded error while saving a customer."));
        }

        try
        {
            var dto = JsonSerializer.Deserialize<LegacyCustomerDto>(body, JsonOptions);
            var mapping = LegacyCustomerMapper.ToDomain(dto);

            if (mapping.IsSuccess)
            {
                return LegacySingleCustomerResponse.Success(mapping.Customer!);
            }

            // Important: unlike GET operations, saveCustomer may return an acknowledgement payload
            // instead of the saved customer. We do not leak that legacy inconsistency to API consumers.
            return LegacySingleCustomerResponse.Success(submittedCustomer);
        }
        catch (JsonException)
        {
            // Important: saveCustomer success response is not reliable. If the HTTP call succeeded
            // and no embedded legacy error was detected, the gateway returns the submitted customer.
            return LegacySingleCustomerResponse.Success(submittedCustomer);
        }
    }

    private static bool ContainsLegacyError(string body, out string error)
    {
        error = string.Empty;

        try
        {
            using var document = JsonDocument.Parse(body);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (!document.RootElement.TryGetProperty("error", out var errorProperty))
            {
                return false;
            }

            error = errorProperty.GetString() ?? string.Empty;
            return !string.IsNullOrWhiteSpace(error);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}

internal sealed record LegacySingleCustomerResponse
{
    private LegacySingleCustomerResponse(
        Domain.Customers.Customer? customer,
        ApplicationError? error)
    {
        Customer = customer;
        Error = error;
    }

    public Domain.Customers.Customer? Customer { get; }

    public ApplicationError? Error { get; }

    public bool IsSuccess => Customer is not null;

    public static LegacySingleCustomerResponse Success(Domain.Customers.Customer customer)
    {
        return new LegacySingleCustomerResponse(customer, null);
    }

    public static LegacySingleCustomerResponse Failure(ApplicationError error)
    {
        return new LegacySingleCustomerResponse(null, error);
    }
}

internal sealed record LegacyCustomerCollectionResponse
{
    private LegacyCustomerCollectionResponse(
        IReadOnlyCollection<Domain.Customers.Customer>? customers,
        ApplicationError? error)
    {
        Customers = customers;
        Error = error;
    }

    public IReadOnlyCollection<Domain.Customers.Customer>? Customers { get; }

    public ApplicationError? Error { get; }

    public bool IsSuccess => Customers is not null;

    public static LegacyCustomerCollectionResponse Success(
        IReadOnlyCollection<Domain.Customers.Customer> customers)
    {
        return new LegacyCustomerCollectionResponse(customers, null);
    }

    public static LegacyCustomerCollectionResponse Failure(ApplicationError error)
    {
        return new LegacyCustomerCollectionResponse(null, error);
    }
}