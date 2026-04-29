# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/ClientIntegrationGateway.Frontend/ClientIntegrationGateway.Frontend.csproj", "src/ClientIntegrationGateway.Frontend/"]

RUN dotnet restore "src/ClientIntegrationGateway.Frontend/ClientIntegrationGateway.Frontend.csproj"

COPY . .

RUN dotnet publish "src/ClientIntegrationGateway.Frontend/ClientIntegrationGateway.Frontend.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# Runtime stage
FROM nginx:1.27-alpine AS runtime

COPY ["src/ClientIntegrationGateway.Frontend/nginx.conf", "/etc/nginx/nginx.conf"]

COPY --from=build /app/publish/wwwroot/ /usr/share/nginx/html/

EXPOSE 80