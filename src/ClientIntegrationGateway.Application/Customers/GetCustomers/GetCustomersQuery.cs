using ClientIntegrationGateway.Domain.Customers;

namespace ClientIntegrationGateway.Application.Customers.GetCustomers;

public sealed record GetCustomersQuery(CustomerStatus Status);