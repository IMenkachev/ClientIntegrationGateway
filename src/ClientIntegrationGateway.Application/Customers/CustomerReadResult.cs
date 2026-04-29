namespace ClientIntegrationGateway.Application.Customers;

public sealed record CustomerReadResult(
    CustomerDto Customer,
    CustomerDataSource DataSource);