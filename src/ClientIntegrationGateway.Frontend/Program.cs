using ClientIntegrationGateway.Frontend;
using ClientIntegrationGateway.Frontend.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var gatewayBaseUrl = builder.Configuration["GatewayApi:BaseUrl"];

if (string.IsNullOrWhiteSpace(gatewayBaseUrl))
{
    throw new InvalidOperationException("GatewayApi:BaseUrl is required.");
}

builder.Services.AddScoped(_ =>
{
    // The frontend talks only to the clean gateway API, never to the legacy customer API.
    return new HttpClient
    {
        BaseAddress = new Uri(gatewayBaseUrl)
    };
});

builder.Services.AddScoped<GatewayApiClient>();

await builder.Build().RunAsync();