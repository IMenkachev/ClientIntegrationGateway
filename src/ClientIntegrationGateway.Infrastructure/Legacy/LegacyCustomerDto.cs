using System.Text.Json.Serialization;

namespace ClientIntegrationGateway.Infrastructure.Legacy;

internal sealed record LegacyCustomerDto
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("fname")]
    public string? FirstName { get; init; }

    [JsonPropertyName("lname")]
    public string? LastName { get; init; }

    [JsonPropertyName("stat")]
    public int? Status { get; init; }

    [JsonPropertyName("mail")]
    public string? Email { get; init; }
}