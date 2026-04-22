using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace UniRateApi.Models;

/// <summary>
/// VAT rate for a single country.
/// </summary>
public sealed class VatRate
{
    [JsonPropertyName("country_code")]
    public string? CountryCode { get; init; }

    [JsonPropertyName("country_name")]
    public string? CountryName { get; init; }

    [JsonPropertyName("vat_rate")]
    public decimal VatRateValue { get; init; }
}

/// <summary>
/// Response DTO for <c>GET /api/vat/rates</c> (no country filter).
/// </summary>
public sealed class VatRatesResponse
{
    [JsonPropertyName("date")]
    public string? Date { get; init; }

    [JsonPropertyName("total_countries")]
    public int TotalCountries { get; init; }

    [JsonPropertyName("vat_rates")]
    public IReadOnlyDictionary<string, VatRate> VatRates { get; init; }
        = new Dictionary<string, VatRate>();
}
