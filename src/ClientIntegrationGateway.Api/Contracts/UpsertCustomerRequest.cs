namespace ClientIntegrationGateway.Api.Contracts;

public sealed record UpsertCustomerRequest(
    string? FirstName,
    string? LastName,
    string? Email,
    CustomerStatusContract Status);