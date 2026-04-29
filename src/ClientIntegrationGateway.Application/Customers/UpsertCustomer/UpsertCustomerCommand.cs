using ClientIntegrationGateway.Domain.Customers;

namespace ClientIntegrationGateway.Application.Customers.UpsertCustomer;

public sealed record UpsertCustomerCommand(
    string? Id,
    string? FirstName,
    string? LastName,
    string? Email,
    CustomerStatus Status);