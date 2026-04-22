using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace UniRateApi.Models;

/// <summary>
/// Earliest / latest historical coverage for a single currency.
/// </summary>
public sealed class HistoricalLimit
{
    [JsonPropertyName("earliest_date")]
    public string EarliestDate { get; init; } = string.Empty;

    [JsonPropertyName("latest_date")]
    public string LatestDate { get; init; } = string.Empty;

    [JsonPropertyName("total_days")]
    public int? TotalDays { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }
}

/// <summary>
/// Response DTO for <c>GET /api/historical/limits</c>.
/// </summary>
public sealed class HistoricalLimitsResponse
{
    [JsonPropertyName("total_currencies")]
    public int TotalCurrencies { get; init; }

    [JsonPropertyName("data_source")]
    public string? DataSource { get; init; }

    [JsonPropertyName("currencies")]
    public IReadOnlyDictionary<string, HistoricalLimit> Currencies { get; init; }
        = new Dictionary<string, HistoricalLimit>();
}
