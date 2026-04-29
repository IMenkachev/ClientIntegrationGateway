using System.Text.Json.Serialization;
using ClientIntegrationGateway.Api.DependencyInjection;
using ClientIntegrationGateway.Api.Endpoints;
using ClientIntegrationGateway.Api.Middleware;
using ClientIntegrationGateway.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

const string FrontendCorsPolicy = "Frontend";

builder.Services.AddApplicationHandlers();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy =>
    {
        // Development-only CORS policy for the local Blazor frontend.
        policy
            .WithOrigins("http://localhost:5091")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    // Public API enums are serialized as strings to avoid exposing legacy-style magic numbers.
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddProblemDetails();

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();

app.UseCors(FrontendCorsPolicy);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler(exceptionHandlerApp =>
{
    exceptionHandlerApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";

        // Last-resort handler. Known application errors are mapped explicitly by endpoints.
        await Results.Problem(
            title: "An unexpected error occurred.",
            statusCode: StatusCodes.Status500InternalServerError,
            extensions: new Dictionary<string, object?>
            {
                ["traceId"] = context.TraceIdentifier
            }).ExecuteAsync(context);
    });
});

// Local developer convenience: opening http://localhost:5090 redirects to Swagger.
app.MapGet("/", () => Results.Redirect("/swagger"));

app.MapHealthEndpoints();
app.MapCustomerEndpoints();

app.Run();

public partial class Program;