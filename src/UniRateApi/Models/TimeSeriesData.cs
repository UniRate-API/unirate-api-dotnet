using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace UniRateApi.Models;

/// <summary>
/// Internal response DTO for <c>GET /api/historical/timeseries</c>.
/// Exposed for users who want the full envelope; most callers use
/// <see cref="UniRateClient.GetTimeSeriesAsync"/> which returns just the nested
/// date-keyed rate map.
/// </summary>
public sealed class TimeSeriesResponse
{
    [JsonPropertyName("amount")]
    public decimal Amount { get; init; }

    [JsonPropertyName("base")]
    public string? Base { get; init; }

    [JsonPropertyName("start_date")]
    public string? StartDate { get; init; }

    [JsonPropertyName("end_date")]
    public string? EndDate { get; init; }

    [JsonPropertyName("total_days")]
    public int TotalDays { get; init; }

    [JsonPropertyName("currencies")]
    public IReadOnlyList<string>? Currencies { get; init; }

    [JsonPropertyName("data")]
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, decimal>> Data { get; init; }
        = new Dictionary<string, IReadOnlyDictionary<string, decimal>>();
}
