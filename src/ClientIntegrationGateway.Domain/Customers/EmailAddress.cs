using System.Net.Mail;
using ClientIntegrationGateway.Domain.Common;

namespace ClientIntegrationGateway.Domain.Customers;

public readonly record struct EmailAddress
{
    private const int MaxLength = 254;

    public EmailAddress(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("Email address must not be empty.");
        }

        var normalized = value.Trim();

        if (normalized.Length > MaxLength)
        {
            throw new DomainException($"Email address must not exceed {MaxLength} characters.");
        }

        if (!IsValidEmail(normalized))
        {
            throw new DomainException("Email address is not valid.");
        }

        Value = normalized;
    }

    public string Value { get; }

    public override string ToString()
    {
        return Value;
    }

    public static Result<EmailAddress> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result<EmailAddress>.Failure(
                "customer.email.required",
                "Email address is required.");
        }

        var normalized = value.Trim();

        if (normalized.Length > MaxLength)
        {
            return Result<EmailAddress>.Failure(
                "customer.email.too_long",
                $"Email address must not exceed {MaxLength} characters.");
        }

        if (!IsValidEmail(normalized))
        {
            return Result<EmailAddress>.Failure(
                "customer.email.invalid",
                "Email address is not valid.");
        }

        return Result<EmailAddress>.Success(new EmailAddress(normalized));
    }

    private static bool IsValidEmail(string value)
    {
        try
        {
            var address = new MailAddress(value);
            return string.Equals(address.Address, value, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}