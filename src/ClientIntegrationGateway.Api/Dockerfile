# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/ClientIntegrationGateway.Domain/ClientIntegrationGateway.Domain.csproj", "src/ClientIntegrationGateway.Domain/"]
COPY ["src/ClientIntegrationGateway.Application/ClientIntegrationGateway.Application.csproj", "src/ClientIntegrationGateway.Application/"]
COPY ["src/ClientIntegrationGateway.Infrastructure/ClientIntegrationGateway.Infrastructure.csproj", "src/ClientIntegrationGateway.Infrastructure/"]
COPY ["src/ClientIntegrationGateway.Api/ClientIntegrationGateway.Api.csproj", "src/ClientIntegrationGateway.Api/"]

RUN dotnet restore "src/ClientIntegrationGateway.Api/ClientIntegrationGateway.Api.csproj"

COPY . .

RUN dotnet publish "src/ClientIntegrationGateway.Api/ClientIntegrationGateway.Api.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Official ASP.NET Core container images use port 8080 by default from .NET 8 onward.
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_EnableDiagnostics=0

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "ClientIntegrationGateway.Api.dll"]