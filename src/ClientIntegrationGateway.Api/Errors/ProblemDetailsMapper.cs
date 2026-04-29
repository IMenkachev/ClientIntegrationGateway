using ClientIntegrationGateway.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace ClientIntegrationGateway.Api.Errors;

internal static class ProblemDetailsMapper
{
    public static IResult ToProblemDetails(ApplicationError error, HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(httpContext);

        var statusCode = ToStatusCode(error.Type);

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = ToTitle(error.Type),
            Detail = error.Message,
            Type = $"https://httpstatuses.com/{statusCode}",
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["errorCode"] = error.Code;
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        // Important: internal legacy details are intentionally not exposed.
        // The public API returns stable problem details, not raw downstream errors.
        return Results.Problem(problemDetails);
    }

    private static int ToStatusCode(ErrorType errorType)
    {
        return errorType switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.BadGateway => StatusCodes.Status502BadGateway,
            ErrorType.ServiceUnavailable => StatusCodes.Status503ServiceUnavailable,
            ErrorType.Timeout => StatusCodes.Status504GatewayTimeout,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };
    }

    private static string ToTitle(ErrorType errorType)
    {
        return errorType switch
        {
            ErrorType.Validation => "The request is invalid.",
            ErrorType.NotFound => "The requested resource was not found.",
            ErrorType.BadGateway => "The downstream customer system returned an invalid response.",
            ErrorType.ServiceUnavailable => "The downstream customer system is unavailable.",
            ErrorType.Timeout => "The downstream customer system timed out.",
            ErrorType.Conflict => "The request conflicts with the current state.",
            _ => "An unexpected error occurred."
        };
    }
}