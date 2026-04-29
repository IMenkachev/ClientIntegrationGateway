namespace ClientIntegrationGateway.Api.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => Results.Ok(new
        {
            status = "Healthy",
            service = "ClientIntegrationGateway"
        }))
            .WithTags("Health")
            .WithName("HealthCheck");

        return app;
    }
}