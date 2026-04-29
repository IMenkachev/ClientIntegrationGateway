namespace ClientIntegrationGateway.Frontend.Models;

public sealed record UpsertCustomerRequest(
    string FirstName,
    string LastName,
    string Email,
    CustomerStatus Status);