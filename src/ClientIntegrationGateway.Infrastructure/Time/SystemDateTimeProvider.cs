using ClientIntegrationGateway.Application.Abstractions;

namespace ClientIntegrationGateway.Infrastructure.Time;

internal sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}