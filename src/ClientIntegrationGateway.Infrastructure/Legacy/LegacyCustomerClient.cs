using System.Net.Http.Json;
using ClientIntegrationGateway.Application.Abstractions;
using ClientIntegrationGateway.Application.Common;
using ClientIntegrationGateway.Domain.Customers;
using ClientIntegrationGateway.Infrastructure.Resilience;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClientIntegrationGateway.Infrastructure.Legacy;

internal sealed class LegacyCustomerClient : ICustomerIntegrationClient
{
    private readonly HttpClient _httpClient;
    private readonly LegacyCustomerOptions _options;
    private readonly LegacyResilienceExecutor _resilienceExecutor;
    private readonly ILogger<LegacyCustomerClient> _logger;

    public LegacyCustomerClient(
        HttpClient httpClient,
        IOptions<LegacyCustomerOptions> options,
        LegacyResilienceExecutor resilienceExecutor,
        ILogger<LegacyCustomerClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _resilienceExecutor = resilienceExecutor;
        _logger = logger;
    }

    public async Task<ApplicationResult<Customer>> GetByIdAsync(
        CustomerId id,
        CancellationToken cancellationToken)
    {
        var resilienceResult = await _resilienceExecutor.ExecuteAsync(
            operation: async ct =>
            {
                using var timeoutCts = CreateTimeoutToken(ct);

                var requestUri = $"/api/getCustomer?id={Uri.EscapeDataString(id.Value)}";

                _logger.LogInformation("Calling legacy customer API: GET {RequestUri}", requestUri);

                using var response = await _httpClient.GetAsync(
                    requestUri,
                    timeoutCts.Token);

                return await LegacyResponseInterpreter.ReadSingleCustomerAsync(
                    response,
                    timeoutCts.Token);
            },
            isSuccess: response => response.IsSuccess,
            cancellationToken);

        if (!resilienceResult.IsSuccess)
        {
            return ApplicationResult<Customer>.Failure(resilienceResult.Error!);
        }

        var legacyResponse = resilienceResult.Value!;

        if (!legacyResponse.IsSuccess)
        {
            return ApplicationResult<Customer>.Failure(legacyResponse.Error!);
        }

        return ApplicationResult<Customer>.Success(legacyResponse.Customer!);
    }

    public async Task<ApplicationResult<IReadOnlyCollection<Customer>>> GetByStatusAsync(
        CustomerStatus status,
        CancellationToken cancellationToken)
    {
        var legacyStatus = status switch
        {
            CustomerStatus.Active => 1,
            CustomerStatus.Inactive => 0,
            _ => 99
        };

        var resilienceResult = await _resilienceExecutor.ExecuteAsync(
            operation: async ct =>
            {
                using var timeoutCts = CreateTimeoutToken(ct);

                var requestUri = $"/api/customers?status={legacyStatus}";

                _logger.LogInformation("Calling legacy customer API: GET {RequestUri}", requestUri);

                using var response = await _httpClient.GetAsync(
                    requestUri,
                    timeoutCts.Token);

                return await LegacyResponseInterpreter.ReadCustomerCollectionAsync(
                    response,
                    timeoutCts.Token);
            },
            isSuccess: response => response.IsSuccess,
            cancellationToken);

        if (!resilienceResult.IsSuccess)
        {
            return ApplicationResult<IReadOnlyCollection<Customer>>.Failure(resilienceResult.Error!);
        }

        var legacyResponse = resilienceResult.Value!;

        if (!legacyResponse.IsSuccess)
        {
            return ApplicationResult<IReadOnlyCollection<Customer>>.Failure(legacyResponse.Error!);
        }

        return ApplicationResult<IReadOnlyCollection<Customer>>.Success(legacyResponse.Customers!);
    }

    public async Task<ApplicationResult<Customer>> UpsertAsync(
        Customer customer,
        CancellationToken cancellationToken)
    {
        var legacyCustomer = LegacyCustomerMapper.ToLegacy(customer);

        var resilienceResult = await _resilienceExecutor.ExecuteAsync(
            operation: async ct =>
            {
                using var timeoutCts = CreateTimeoutToken(ct);

                const string requestUri = "/api/saveCustomer";

                _logger.LogInformation("Calling legacy customer API: POST {RequestUri}", requestUri);

                // Assumption: saveCustomer is idempotent for the same customer id because it creates or updates by id.
                using var response = await _httpClient.PostAsJsonAsync(
                    requestUri,
                    legacyCustomer,
                    timeoutCts.Token);

                return await LegacyResponseInterpreter.ReadSaveCustomerAsync(
                     response,
                     customer,
                     timeoutCts.Token);
            },
            isSuccess: response => response.IsSuccess,
            cancellationToken);

        if (!resilienceResult.IsSuccess)
        {
            return ApplicationResult<Customer>.Failure(resilienceResult.Error!);
        }

        var legacyResponse = resilienceResult.Value!;

        if (!legacyResponse.IsSuccess)
        {
            return ApplicationResult<Customer>.Failure(legacyResponse.Error!);
        }

        return ApplicationResult<Customer>.Success(legacyResponse.Customer!);
    }

    private CancellationTokenSource CreateTimeoutToken(CancellationToken cancellationToken)
    {
        var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        return timeoutCts;
    }
}