namespace ClientIntegrationGateway.Api.Contracts;

public sealed record CustomerResponse(
    string Id,
    string FirstName,
    string LastName,
    string Email,
    CustomerStatusContract Status);