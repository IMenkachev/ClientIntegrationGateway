using ClientIntegrationGateway.Domain.Customers;

namespace ClientIntegrationGateway.Application.Customers;

public sealed record CustomerDto(
    string Id,
    string FirstName,
    string LastName,
    string Email,
    CustomerStatus Status)
{
    public static CustomerDto FromDomain(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);

        return new CustomerDto(
            customer.Id.Value,
            customer.FirstName,
            customer.LastName,
            customer.Email.Value,
            customer.Status);
    }
}