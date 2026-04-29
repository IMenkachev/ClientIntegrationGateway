using ClientIntegrationGateway.Domain.Common;

namespace ClientIntegrationGateway.Domain.Customers;

public sealed class Customer
{
    private const int MaxNameLength = 100;

    private Customer(
        CustomerId id,
        string firstName,
        string lastName,
        EmailAddress email,
        CustomerStatus status)
    {
        Id = id;
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        Status = status;
    }

    public CustomerId Id { get; }

    public string FirstName { get; }

    public string LastName { get; }

    public EmailAddress Email { get; }

    public CustomerStatus Status { get; }

    public bool IsActive => Status == CustomerStatus.Active;

    public static Result<Customer> Create(
        string? id,
        string? firstName,
        string? lastName,
        string? email,
        CustomerStatus status)
    {
        var customerId = CustomerId.Create(id);

        if (customerId.IsFailure)
        {
            return Result<Customer>.Failure(customerId.ErrorCode!, customerId.ErrorMessage!);
        }

        var normalizedFirstName = NormalizeRequiredName(firstName, "firstName");

        if (normalizedFirstName.IsFailure)
        {
            return Result<Customer>.Failure(
                normalizedFirstName.ErrorCode!,
                normalizedFirstName.ErrorMessage!);
        }

        var normalizedLastName = NormalizeRequiredName(lastName, "lastName");

        if (normalizedLastName.IsFailure)
        {
            return Result<Customer>.Failure(
                normalizedLastName.ErrorCode!,
                normalizedLastName.ErrorMessage!);
        }

        var customerEmail = EmailAddress.Create(email);

        if (customerEmail.IsFailure)
        {
            return Result<Customer>.Failure(customerEmail.ErrorCode!, customerEmail.ErrorMessage!);
        }

        return Result<Customer>.Success(
            new Customer(
                customerId.Value,
                normalizedFirstName.Value!,
                normalizedLastName.Value!,
                customerEmail.Value,
                status));
    }

    public static Customer Rehydrate(
        CustomerId id,
        string firstName,
        string lastName,
        EmailAddress email,
        CustomerStatus status)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);

        return new Customer(
            id,
            firstName.Trim(),
            lastName.Trim(),
            email,
            status);
    }

    private static Result<string> NormalizeRequiredName(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<string>.Failure(
                $"customer.{fieldName}.required",
                $"{fieldName} is required.");
        }

        var normalized = value.Trim();

        if (normalized.Length > MaxNameLength)
        {
            return Result<string>.Failure(
                $"customer.{fieldName}.too_long",
                $"{fieldName} must not exceed {MaxNameLength} characters.");
        }

        return Result<string>.Success(normalized);
    }
}