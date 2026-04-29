using ClientIntegrationGateway.Domain.Common;

namespace ClientIntegrationGateway.Domain.Customers;

public readonly record struct CustomerId
{
    public CustomerId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("Customer id must not be empty.");
        }

        Value = value.Trim();
    }

    public string Value { get; }

    public override string ToString()
    {
        return Value;
    }

    public static Result<CustomerId> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<CustomerId>.Failure(
                "customer.id.required",
                "Customer id is required.");
        }

        return Result<CustomerId>.Success(new CustomerId(value));
    }
}