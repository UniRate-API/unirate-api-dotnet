using System.Text.Json.Serialization;

namespace UniRateApi.Models;

/// <summary>
/// Response DTO for <c>GET /api/vat/rates?country=XX</c>.
/// </summary>
public sealed class VatRateResponse
{
    [JsonPropertyName("country")]
    public string? Country { get; init; }

    [JsonPropertyName("vat_data")]
    public VatRate VatData { get; init; } = new();
}
