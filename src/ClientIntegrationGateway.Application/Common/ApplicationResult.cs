namespace ClientIntegrationGateway.Application.Common;

public sealed class ApplicationResult<T>
{
    private ApplicationResult(T? value, ApplicationError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public ApplicationError? Error { get; }

    public bool IsSuccess => Error is null;

    public bool IsFailure => Error is not null;

    public static ApplicationResult<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new ApplicationResult<T>(value, null);
    }

    public static ApplicationResult<T> Failure(ApplicationError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        return new ApplicationResult<T>(default, error);
    }
}