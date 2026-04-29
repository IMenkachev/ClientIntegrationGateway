namespace ClientIntegrationGateway.Frontend.Models;

public sealed record ApiError(
    string Title,
    string Detail,
    int Status,
    string? ErrorCode,
    string? TraceId);