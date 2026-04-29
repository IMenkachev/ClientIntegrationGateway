namespace ClientIntegrationGateway.Application.Common;

public sealed record ApplicationError(
    string Code,
    string Message,
    ErrorType Type)
{
    public static ApplicationError Validation(string code, string message)
    {
        return new ApplicationError(code, message, ErrorType.Validation);
    }

    public static ApplicationError NotFound(string code, string message)
    {
        return new ApplicationError(code, message, ErrorType.NotFound);
    }

    public static ApplicationError BadGateway(string code, string message)
    {
        return new ApplicationError(code, message, ErrorType.BadGateway);
    }

    public static ApplicationError ServiceUnavailable(string code, string message)
    {
        return new ApplicationError(code, message, ErrorType.ServiceUnavailable);
    }

    public static ApplicationError Timeout(string code, string message)
    {
        return new ApplicationError(code, message, ErrorType.Timeout);
    }

    public static ApplicationError Conflict(string code, string message)
    {
        return new ApplicationError(code, message, ErrorType.Conflict);
    }
}