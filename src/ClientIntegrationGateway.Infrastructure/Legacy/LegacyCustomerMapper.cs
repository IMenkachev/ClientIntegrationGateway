using ClientIntegrationGateway.Domain.Customers;

namespace ClientIntegrationGateway.Infrastructure.Legacy;

internal static class LegacyCustomerMapper
{
    public static LegacyCustomerDto ToLegacy(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);

        return new LegacyCustomerDto
        {
            Id = customer.Id.Value,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            Email = customer.Email.Value,
            Status = customer.Status switch
            {
                CustomerStatus.Active => 1,
                CustomerStatus.Inactive => 0,
                _ => throw new InvalidOperationException($"Unsupported customer status '{customer.Status}'.")
            }
        };
    }

    public static LegacyCustomerMappingResult ToDomain(LegacyCustomerDto? legacyCustomer)
    {
        if (legacyCustomer is null)
        {
            return LegacyCustomerMappingResult.Invalid("Legacy customer payload is empty.");
        }

        if (legacyCustomer.Status is not 0 and not 1)
        {
            return LegacyCustomerMappingResult.Invalid("Legacy customer status is invalid.");
        }

        var status = legacyCustomer.Status == 1
            ? CustomerStatus.Active
            : CustomerStatus.Inactive;

        var customer = Customer.Create(
            legacyCustomer.Id,
            legacyCustomer.FirstName,
            legacyCustomer.LastName,
            legacyCustomer.Email,
            status);

        if (customer.IsFailure)
        {
            // Important: invalid legacy data is treated as a downstream contract problem,
            // not as a consumer validation problem.
            return LegacyCustomerMappingResult.Invalid(customer.ErrorMessage ?? "Legacy customer payload is invalid.");
        }

        return LegacyCustomerMappingResult.Success(customer.Value!);
    }
}

internal sealed record LegacyCustomerMappingResult
{
    private LegacyCustomerMappingResult(Customer? customer, string? error)
    {
        Customer = customer;
        Error = error;
    }

    public Customer? Customer { get; }

    public string? Error { get; }

    public bool IsSuccess => Customer is not null;

    public static LegacyCustomerMappingResult Success(Customer customer)
    {
        return new LegacyCustomerMappingResult(customer, null);
    }

    public static LegacyCustomerMappingResult Invalid(string error)
    {
        return new LegacyCustomerMappingResult(null, error);
    }
}