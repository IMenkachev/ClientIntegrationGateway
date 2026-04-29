namespace ClientIntegrationGateway.Frontend.Models;

public sealed record CustomerResponse(
    string Id,
    string FirstName,
    string LastName,
    string Email,
    CustomerStatus Status);