namespace ClientIntegrationGateway.Frontend.Models;

public sealed record HealthResponse(
    string Status,
    string Service);