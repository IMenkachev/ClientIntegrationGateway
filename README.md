# Client Integration Gateway

Client Integration Gateway is a .NET integration boundary that exposes a clean REST API for internal consumers while consuming an unreliable third-party legacy Customer API as-is.

The gateway protects consumers from legacy-specific contracts, invalid responses, transient failures, timeouts, and embedded legacy errors.

## Use Cases

- Retrieve a customer by ID
- Retrieve active customers
- Create or update a customer

## Architecture

```text
Internal Consumers / Blazor Frontend
        |
        v
ClientIntegrationGateway.Api
        |
        v
ClientIntegrationGateway.Application
        |        \
        |         -> ICustomerReadCache
        v
ICustomerIntegrationClient
        |
        v
ClientIntegrationGateway.Infrastructure
        |
        v
Legacy Customer API
```

## Projects

- `ClientIntegrationGateway.Api` - Minimal API endpoints, public contracts, Swagger, Problem Details, CORS, correlation IDs.
- `ClientIntegrationGateway.Application` - Use case orchestration, cache fallback, application-level errors.
- `ClientIntegrationGateway.Domain` - Customer model, value objects, domain validation.
- `ClientIntegrationGateway.Infrastructure` - Legacy HTTP client, legacy DTO mapping, response interpretation, retry, timeout, circuit breaker, memory cache.
- `ClientIntegrationGateway.Frontend` - Optional Blazor WebAssembly UI that consumes only the gateway API.
- `ClientIntegrationGateway.UnitTests` - Unit tests for domain, application, and legacy integration behavior.

## Legacy API Isolation

The legacy API uses inconsistent endpoint names, abbreviated fields, magic status numbers, unreliable responses, and embedded errors in `200 OK` responses.

Example legacy payload:

```json
{
  "id": "1",
  "fname": "John",
  "lname": "Doe",
  "stat": 1,
  "mail": "john@demo.com"
}
```

The public gateway model is normalized:

```json
{
  "id": "1",
  "firstName": "John",
  "lastName": "Doe",
  "email": "john@demo.com",
  "status": "Active"
}
```

Legacy field names and status numbers are kept inside `ClientIntegrationGateway.Infrastructure`.

## Public API

Default API URL:

```text
http://localhost:5090
```

Endpoints:

```http
GET /health
GET /api/v1/customers/{id}
GET /api/v1/customers?status=active
PUT /api/v1/customers/{id}
```

Successful customer read responses include `X-Data-Source`:

- `legacy` - response came from the legacy API
- `cache-fresh` - legacy failed and a fresh cached value was used
- `cache-stale` - legacy failed and a stale cached value was used

Errors are returned as ProblemDetails with stable gateway error codes.

## Resilience and Cache Fallback

The gateway uses:

- per-request timeout
- retry with exponential backoff and jitter
- simple circuit breaker
- legacy response interpretation for invalid JSON, invalid payloads, and embedded errors
- in-memory read cache fallback

Cache entries have two windows:

- Fresh window - returned as `cache-fresh`
- Stale window - retained longer and returned as `cache-stale` if the legacy API is unavailable

Writes go through the legacy API. After a successful write, the individual customer cache is refreshed and collection caches are invalidated.

## Frontend

The optional Blazor WebAssembly frontend runs at:

```text
http://localhost:5091
```

It supports:

- gateway health check
- search customer by ID
- load active customers
- create or update customer
- display normalized API errors
- show whether data came from legacy, fresh cache, or stale cache

The frontend never calls the legacy API directly.

## Running Locally

Prerequisites:

- Docker Desktop
- .NET SDK 10.0

The legacy API is expected to run separately on:

```text
http://localhost:8080
```

Start the gateway API and frontend:

```powershell
docker compose up --build
```

Useful URLs:

| Component | URL |
| --- | --- |
| Frontend | http://localhost:5091 |
| Gateway Swagger | http://localhost:5090/swagger |
| Gateway Health | http://localhost:5090/health |
| Customer by ID | http://localhost:5090/api/v1/customers/1 |
| Legacy API | http://localhost:8080 |

## Running Tests

```powershell
dotnet test ClientIntegrationGateway.slnx
```

The test suite focuses on:

- domain validation
- application handler behavior
- cache fallback behavior
- legacy mapping
- legacy response interpretation

In a real client project, the next testing step would be integration or contract tests against the Dockerized legacy API, for example with Testcontainers or a dedicated docker-compose test profile.

## Azure Considerations

For an Azure-based production environment, this service would fit well as a small containerized integration service.

Recommended hosting options:

- Azure Container Apps for a lightweight containerized microservice with autoscaling
- Azure App Service for Containers if the team prefers App Service operational workflows
- Azure Kubernetes Service only if the wider platform already standardizes on AKS

Configuration and secrets:

- Keep non-secret settings in environment variables or Azure App Configuration
- Store legacy API credentials, if introduced, in Azure Key Vault
- Use Managed Identity to access Key Vault and platform dependencies
- Avoid committing environment-specific URLs or secrets to source control

Monitoring and logging:

- Send structured logs and traces to Application Insights
- Preserve `X-Correlation-Id` across gateway logs and downstream calls
- Track dependency duration, retry count, circuit breaker state, cache fallback source, and legacy error categories
- Add dashboards and alerts for elevated `502`, `503`, `504`, timeout rate, and stale cache usage

Microservices fit:

- The gateway acts as an anti-corruption boundary around the vendor-owned legacy system
- Internal consumers depend on the clean gateway contract, not on the legacy API
- The gateway can evolve independently as a bounded integration service
- If more legacy domains are added, split by business capability rather than building one large generic gateway

Production hardening:

- Add authentication and authorization for internal consumers
- Add rate limiting and request size limits
- Add readiness health checks that validate required configuration and legacy reachability
- Replace the simple custom resilience implementation with `Microsoft.Extensions.Http.Resilience` or Polly if richer policies are needed
- Consider distributed cache if multiple gateway instances must share fallback data
