using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using UniRateApi.Exceptions;
using UniRateApi.Models;

namespace UniRateApi;

/// <summary>
/// Official .NET client for the UniRate API.
/// </summary>
/// <remarks>
/// Sign up at <see href="https://unirateapi.com"/> for a free API key. The client
/// is thread-safe and is designed to be long-lived — instantiate once and reuse.
/// </remarks>
public sealed class UniRateClient : IDisposable
{
    /// <summary>Default base URL for the UniRate API.</summary>
    public const string DefaultBaseUrl = "https://api.unirateapi.com";

    /// <summary>Client library version (must match the .csproj <c>Version</c>).</summary>
    public const string ClientVersion = "0.1.0";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = false,
        Converters =
        {
            new FlexibleDecimalConverter(),
            new FlexibleNullableDecimalConverter(),
        },
    };

    private readonly string _apiKey;
    private readonly Uri _baseUrl;
    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;

    /// <summary>
    /// Creates a new client with a freshly-configured internal <see cref="HttpClient"/>.
    /// </summary>
    /// <param name="apiKey">API key (required).</param>
    /// <param name="baseUrl">Optional override of the base URL.</param>
    /// <param name="timeout">HTTP timeout (default 30 seconds).</param>
    public UniRateClient(string apiKey, string? baseUrl = null, TimeSpan? timeout = null)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("API key must not be empty", nameof(apiKey));

        _apiKey = apiKey;
        _baseUrl = new Uri(baseUrl ?? DefaultBaseUrl);
        _httpClient = new HttpClient
        {
            BaseAddress = _baseUrl,
            Timeout = timeout ?? TimeSpan.FromSeconds(30),
        };
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd($"unirate-dotnet/{ClientVersion}");
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _ownsHttpClient = true;
    }

    /// <summary>
    /// Creates a new client wrapping an externally-owned <see cref="HttpClient"/>.
    /// The caller retains ownership and is responsible for disposal. This overload
    /// is the recommended one when using <c>IHttpClientFactory</c> or tests that
    /// inject a custom <see cref="HttpMessageHandler"/>.
    /// </summary>
    /// <param name="apiKey">API key (required).</param>
    /// <param name="httpClient">An <see cref="HttpClient"/> instance. If its
    /// <see cref="HttpClient.BaseAddress"/> is null, <see cref="DefaultBaseUrl"/> is used.</param>
    public UniRateClient(string apiKey, HttpClient httpClient)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("API key must not be empty", nameof(apiKey));
        if (httpClient is null) throw new ArgumentNullException(nameof(httpClient));

        _apiKey = apiKey;
        _httpClient = httpClient;
        _baseUrl = httpClient.BaseAddress ?? new Uri(DefaultBaseUrl);
        _ownsHttpClient = false;

        // Make sure required headers are present without stomping existing ones.
        if (!_httpClient.DefaultRequestHeaders.UserAgent.Any())
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd($"unirate-dotnet/{ClientVersion}");
        if (!_httpClient.DefaultRequestHeaders.Accept.Any(h => h.MediaType == "application/json"))
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    // ------------------------------------------------------------------
    // Current rates & conversion
    // ------------------------------------------------------------------

    /// <summary>Fetches the exchange rate between two currencies.</summary>
    public async Task<decimal> GetRateAsync(
        string from,
        string to,
        CancellationToken cancellationToken = default)
    {
        var body = await RequestAsync<RateResponse>(
            "/api/rates",
            new Dictionary<string, string?>
            {
                ["from"] = from.ToUpperInvariant(),
                ["to"] = to.ToUpperInvariant(),
            },
            cancellationToken).ConfigureAwait(false);
        return body.Rate;
    }

    /// <summary>Fetches all exchange rates for a base currency.</summary>
    public async Task<IReadOnlyDictionary<string, decimal>> GetAllRatesAsync(
        string from = "USD",
        CancellationToken cancellationToken = default)
    {
        var body = await RequestAsync<RatesResponse>(
            "/api/rates",
            new Dictionary<string, string?>
            {
                ["from"] = from.ToUpperInvariant(),
            },
            cancellationToken).ConfigureAwait(false);
        return body.Rates;
    }

    /// <summary>Converts an amount from one currency to another at the current rate.</summary>
    public async Task<decimal> ConvertAsync(
        decimal amount,
        string from,
        string to,
        CancellationToken cancellationToken = default)
    {
        var body = await RequestAsync<ConvertResponse>(
            "/api/convert",
            new Dictionary<string, string?>
            {
                ["amount"] = amount.ToString(CultureInfo.InvariantCulture),
                ["from"] = from.ToUpperInvariant(),
                ["to"] = to.ToUpperInvariant(),
            },
            cancellationToken).ConfigureAwait(false);
        return body.Result;
    }

    /// <summary>Returns the list of supported currency codes.</summary>
    public async Task<IReadOnlyList<string>> GetSupportedCurrenciesAsync(
        CancellationToken cancellationToken = default)
    {
        var body = await RequestAsync<CurrenciesResponse>(
            "/api/currencies",
            new Dictionary<string, string?>(),
            cancellationToken).ConfigureAwait(false);
        return body.Currencies;
    }

    // ------------------------------------------------------------------
    // Historical data (Pro-gated on free tier)
    // ------------------------------------------------------------------

    /// <summary>Fetches a historical exchange rate for a specific date.</summary>
    /// <param name="date">ISO date string <c>YYYY-MM-DD</c>.</param>
    public async Task<decimal> GetHistoricalRateAsync(
        string date,
        string from,
        string to,
        CancellationToken cancellationToken = default)
    {
        var body = await RequestAsync<RateResponse>(
            "/api/historical/rates",
            new Dictionary<string, string?>
            {
                ["date"] = date,
                ["amount"] = "1",
                ["from"] = from.ToUpperInvariant(),
                ["to"] = to.ToUpperInvariant(),
            },
            cancellationToken).ConfigureAwait(false);
        return body.Rate;
    }

    /// <summary>Fetches all historical rates for a base currency on a given date.</summary>
    public async Task<IReadOnlyDictionary<string, decimal>> GetAllHistoricalRatesAsync(
        string date,
        string from = "USD",
        CancellationToken cancellationToken = default)
    {
        var body = await RequestAsync<RatesResponse>(
            "/api/historical/rates",
            new Dictionary<string, string?>
            {
                ["date"] = date,
                ["amount"] = "1",
                ["from"] = from.ToUpperInvariant(),
            },
            cancellationToken).ConfigureAwait(false);
        return body.Rates;
    }

    /// <summary>
    /// Thin alias over <see cref="GetAllHistoricalRatesAsync"/>, kept for
    /// method-surface parity with the Python/Node/Swift clients.
    /// </summary>
    public Task<IReadOnlyDictionary<string, decimal>> GetHistoricalRatesAsync(
        string date,
        string @base = "USD",
        CancellationToken cancellationToken = default)
        => GetAllHistoricalRatesAsync(date, @base, cancellationToken);

    /// <summary>Converts an amount using a historical exchange rate.</summary>
    public async Task<decimal> ConvertHistoricalAsync(
        decimal amount,
        string from,
        string to,
        string date,
        CancellationToken cancellationToken = default)
    {
        var body = await RequestAsync<ConvertResponse>(
            "/api/historical/rates",
            new Dictionary<string, string?>
            {
                ["date"] = date,
                ["amount"] = amount.ToString(CultureInfo.InvariantCulture),
                ["from"] = from.ToUpperInvariant(),
                ["to"] = to.ToUpperInvariant(),
            },
            cancellationToken).ConfigureAwait(false);
        return body.Result;
    }

    /// <summary>Fetches a time series of exchange rates (up to 5 years).</summary>
    public async Task<IReadOnlyDictionary<string, IReadOnlyDictionary<string, decimal>>> GetTimeSeriesAsync(
        string startDate,
        string endDate,
        string @base = "USD",
        IEnumerable<string>? currencies = null,
        decimal amount = 1m,
        CancellationToken cancellationToken = default)
    {
        var query = new Dictionary<string, string?>
        {
            ["start_date"] = startDate,
            ["end_date"] = endDate,
            ["amount"] = amount.ToString(CultureInfo.InvariantCulture),
            ["base"] = @base.ToUpperInvariant(),
        };
        if (currencies is not null)
        {
            var upper = currencies.Select(c => c.ToUpperInvariant()).ToArray();
            if (upper.Length > 0)
                query["currencies"] = string.Join(",", upper);
        }

        var body = await RequestAsync<TimeSeriesResponse>(
            "/api/historical/timeseries",
            query,
            cancellationToken).ConfigureAwait(false);
        return body.Data;
    }

    /// <summary>Fetches available historical-data coverage per currency.</summary>
    public Task<HistoricalLimitsResponse> GetHistoricalLimitsAsync(
        CancellationToken cancellationToken = default)
        => RequestAsync<HistoricalLimitsResponse>(
            "/api/historical/limits",
            new Dictionary<string, string?>(),
            cancellationToken);

    // ------------------------------------------------------------------
    // VAT
    // ------------------------------------------------------------------

    /// <summary>Fetches VAT rates for all countries.</summary>
    public Task<VatRatesResponse> GetVatRatesAsync(CancellationToken cancellationToken = default)
        => RequestAsync<VatRatesResponse>(
            "/api/vat/rates",
            new Dictionary<string, string?>(),
            cancellationToken);

    /// <summary>Fetches the VAT rate for a specific country (ISO-3166 alpha-2 code).</summary>
    public Task<VatRateResponse> GetVatRateAsync(
        string country,
        CancellationToken cancellationToken = default)
        => RequestAsync<VatRateResponse>(
            "/api/vat/rates",
            new Dictionary<string, string?>
            {
                ["country"] = country.ToUpperInvariant(),
            },
            cancellationToken);

    // ------------------------------------------------------------------
    // Internals
    // ------------------------------------------------------------------

    private async Task<T> RequestAsync<T>(
        string path,
        IDictionary<string, string?> query,
        CancellationToken cancellationToken)
    {
        var url = BuildUrl(path, query);
        HttpResponseMessage response;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            // Accept header is set as a default on _httpClient, but some handlers
            // (mocks in particular) may not preserve defaults. Belt-and-braces:
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new UniRateException($"Network error: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Timeout — TaskCanceledException wraps it when cancellationToken was not triggered.
            throw new UniRateException($"Request timed out: {ex.Message}", ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            switch ((int)response.StatusCode)
            {
                case >= 200 and < 300:
                    break;
                case 400:
                    throw new InvalidDateException(string.IsNullOrEmpty(body)
                        ? "Invalid request parameters"
                        : body);
                case 401:
                    throw new AuthenticationException();
                case 403:
                    throw new ApiException(403, body, "Endpoint requires a Pro subscription");
                case 404:
                    throw new InvalidCurrencyException();
                case 429:
                    throw new RateLimitException();
                case 503:
                    throw new ApiException(503, body, "Service unavailable");
                default:
                    throw new ApiException((int)response.StatusCode, body);
            }

            if (string.IsNullOrWhiteSpace(body))
                throw new UniRateException("Empty response body from server");

            try
            {
                var parsed = JsonSerializer.Deserialize<T>(body, JsonOptions);
                if (parsed is null)
                    throw new UniRateException("Response deserialized to null");
                return parsed;
            }
            catch (JsonException ex)
            {
                throw new UniRateException($"Failed to decode response: {ex.Message}", ex);
            }
        }
    }

    private Uri BuildUrl(string path, IDictionary<string, string?> query)
    {
        // Build query string manually (System.Web.HttpUtility is not available on net8.0 by default).
        var parts = new List<string>(query.Count + 1);
        foreach (var kvp in query)
        {
            if (kvp.Value is null) continue;
            parts.Add($"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}");
        }
        parts.Add($"api_key={Uri.EscapeDataString(_apiKey)}");

        // Relative path against the baseUrl.
        var trimmedBase = _baseUrl.GetLeftPart(UriPartial.Authority).TrimEnd('/');
        var trimmedPath = path.StartsWith("/", StringComparison.Ordinal) ? path : "/" + path;
        return new Uri($"{trimmedBase}{trimmedPath}?{string.Join("&", parts)}");
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_ownsHttpClient)
            _httpClient.Dispose();
    }

    // ------------------------------------------------------------------
    // Response DTOs (internal)
    // ------------------------------------------------------------------

    private sealed class RateResponse
    {
        [JsonPropertyName("rate")]
        public decimal Rate { get; init; }
    }

    private sealed class RatesResponse
    {
        [JsonPropertyName("rates")]
        public IReadOnlyDictionary<string, decimal> Rates { get; init; }
            = new Dictionary<string, decimal>();
    }

    private sealed class ConvertResponse
    {
        [JsonPropertyName("result")]
        public decimal Result { get; init; }
    }

    private sealed class CurrenciesResponse
    {
        [JsonPropertyName("currencies")]
        public IReadOnlyList<string> Currencies { get; init; } = Array.Empty<string>();
    }

    // ------------------------------------------------------------------
    // JSON converters — the API returns rate values as JSON strings (e.g.
    // "0.9321") in some shapes and as numbers in others, so accept both.
    // ------------------------------------------------------------------

    private sealed class FlexibleDecimalConverter : JsonConverter<decimal>
    {
        public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
            {
                var s = reader.GetString();
                if (decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
                    return d;
                throw new JsonException($"Cannot parse '{s}' as decimal");
            }
            if (reader.TokenType == JsonTokenType.Number)
            {
                return reader.GetDecimal();
            }
            throw new JsonException($"Unexpected token {reader.TokenType} when parsing decimal");
        }

        public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options)
            => writer.WriteNumberValue(value);
    }

    private sealed class FlexibleNullableDecimalConverter : JsonConverter<decimal?>
    {
        public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return null;
            if (reader.TokenType == JsonTokenType.String)
            {
                var s = reader.GetString();
                if (string.IsNullOrEmpty(s)) return null;
                if (decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
                    return d;
                throw new JsonException($"Cannot parse '{s}' as decimal");
            }
            if (reader.TokenType == JsonTokenType.Number)
                return reader.GetDecimal();
            throw new JsonException($"Unexpected token {reader.TokenType} when parsing decimal?");
        }

        public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options)
        {
            if (value.HasValue) writer.WriteNumberValue(value.Value);
            else writer.WriteNullValue();
        }
    }
}
