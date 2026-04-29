using ClientIntegrationGateway.Domain.Customers;

namespace ClientIntegrationGateway.UnitTests.TestDoubles;

internal static class CustomerFactory
{
    public static Customer ActiveCustomer(
        string id = "1",
        string firstName = "John",
        string lastName = "Doe",
        string email = "john@demo.com")
    {
        var result = Customer.Create(
            id,
            firstName,
            lastName,
            email,
            CustomerStatus.Active);

        if (result.IsFailure)
        {
            throw new InvalidOperationException(result.ErrorMessage);
        }

        return result.Value!;
    }

    public static Customer InactiveCustomer(
        string id = "2",
        string firstName = "Jane",
        string lastName = "Doe",
        string email = "jane@demo.com")
    {
        var result = Customer.Create(
            id,
            firstName,
            lastName,
            email,
            CustomerStatus.Inactive);

        if (result.IsFailure)
        {
            throw new InvalidOperationException(result.ErrorMessage);
        }

        return result.Value!;
    }
}