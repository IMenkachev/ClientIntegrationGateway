using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClientIntegrationGateway.Frontend.Models;

namespace ClientIntegrationGateway.Frontend.Services;

public sealed class GatewayApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    private readonly HttpClient _httpClient;

    public GatewayApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ApiResult<HealthResponse>> GetHealthAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            "/health",
            cancellationToken);

        return await ReadResultAsync<HealthResponse>(response, cancellationToken);
    }

    public async Task<ApiResult<CustomerResponse>> GetCustomerByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            $"/api/v1/customers/{Uri.EscapeDataString(id)}",
            cancellationToken);

        return await ReadResultAsync<CustomerResponse>(response, cancellationToken);
    }

    public async Task<ApiResult<IReadOnlyCollection<CustomerResponse>>> GetActiveCustomersAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            "/api/v1/customers?status=active",
            cancellationToken);

        return await ReadResultAsync<IReadOnlyCollection<CustomerResponse>>(response, cancellationToken);
    }

    public async Task<ApiResult<CustomerResponse>> UpsertCustomerAsync(
        string id,
        UpsertCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PutAsJsonAsync(
            $"/api/v1/customers/{Uri.EscapeDataString(id)}",
            request,
            JsonOptions,
            cancellationToken);

        return await ReadResultAsync<CustomerResponse>(response, cancellationToken);
    }

    private static async Task<ApiResult<T>> ReadResultAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var dataSource = TryGetHeader(response, "X-Data-Source");
        var correlationId = TryGetHeader(response, "X-Correlation-Id");

        if (response.IsSuccessStatusCode)
        {
            var value = await response.Content.ReadFromJsonAsync<T>(
                JsonOptions,
                cancellationToken);

            if (value is null)
            {
                return ApiResult<T>.Failure(
                    new ApiError(
                        "Invalid API response.",
                        "The gateway returned an empty response body.",
                        (int)response.StatusCode,
                        "frontend.empty_response",
                        correlationId),
                    dataSource,
                    correlationId);
            }

            return ApiResult<T>.Success(value, dataSource, correlationId);
        }

        var error = await ReadErrorAsync(response, correlationId, cancellationToken);

        return ApiResult<T>.Failure(error, dataSource, correlationId);
    }

    private static async Task<ApiError> ReadErrorAsync(
        HttpResponseMessage response,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            var root = document.RootElement;

            var title = TryGetString(root, "title") ?? "Gateway request failed.";
            var detail = TryGetString(root, "detail") ?? "The gateway returned an error.";
            var status = TryGetInt(root, "status") ?? (int)response.StatusCode;

            string? errorCode = null;
            string? traceId = correlationId;

            if (root.TryGetProperty("extensions", out var extensions))
            {
                errorCode = TryGetString(extensions, "errorCode");
                traceId ??= TryGetString(extensions, "traceId");
            }

            // ASP.NET ProblemDetails may serialize extension members at the root level.
            errorCode ??= TryGetString(root, "errorCode");
            traceId ??= TryGetString(root, "traceId");

            return new ApiError(title, detail, status, errorCode, traceId);
        }
        catch (JsonException)
        {
            return new ApiError(
                "Gateway request failed.",
                "The gateway returned a non-JSON error response.",
                (int)response.StatusCode,
                "frontend.invalid_error_response",
                correlationId);
        }
    }

    private static string? TryGetHeader(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values)
            ? values.FirstOrDefault()
            : null;
    }

    private static string? TryGetString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        return property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }

    private static int? TryGetInt(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        return property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var value)
            ? value
            : null;
    }
}

public sealed record ApiResult<T>
{
    private ApiResult(
        T? value,
        ApiError? error,
        string? dataSource,
        string? correlationId)
    {
        Value = value;
        Error = error;
        DataSource = dataSource;
        CorrelationId = correlationId;
    }

    public T? Value { get; }

    public ApiError? Error { get; }

    public string? DataSource { get; }

    public string? CorrelationId { get; }

    public bool IsSuccess => Error is null;

    public bool IsFailure => Error is not null;

    public static ApiResult<T> Success(
        T value,
        string? dataSource,
        string? correlationId)
    {
        return new ApiResult<T>(value, null, dataSource, correlationId);
    }

    public static ApiResult<T> Failure(
        ApiError error,
        string? dataSource,
        string? correlationId)
    {
        return new ApiResult<T>(default, error, dataSource, correlationId);
    }
}