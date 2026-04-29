namespace ClientIntegrationGateway.Application.Common;

public enum ErrorType
{
    Validation = 1,
    NotFound = 2,
    BadGateway = 3,
    ServiceUnavailable = 4,
    Timeout = 5,
    Conflict = 6
}