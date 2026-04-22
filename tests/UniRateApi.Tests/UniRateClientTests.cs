using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using UniRateApi.Exceptions;
using Xunit;

namespace UniRateApi.Tests;

public class UniRateClientTests
{
    private const string TestKey = "test-key";
    private static readonly Uri BaseUri = new("https://api.unirateapi.com");

    private static (UniRateClient Client, MockHttpHandler Handler) MakeClient()
    {
        var handler = new MockHttpHandler();
        var http = new HttpClient(handler) { BaseAddress = BaseUri };
        var client = new UniRateClient(TestKey, http);
        return (client, handler);
    }

    private static IDictionary<string, string> QueryOf(HttpRequestMessage request)
    {
        var url = request.RequestUri ?? throw new InvalidOperationException("No URI on request");
        var query = url.Query.TrimStart('?');
        var dict = new Dictionary<string, string>();
        if (string.IsNullOrEmpty(query)) return dict;
        foreach (var pair in query.Split('&'))
        {
            var eq = pair.IndexOf('=');
            if (eq < 0)
            {
                dict[Uri.UnescapeDataString(pair)] = string.Empty;
            }
            else
            {
                var key = Uri.UnescapeDataString(pair.Substring(0, eq));
                var value = Uri.UnescapeDataString(pair.Substring(eq + 1));
                dict[key] = value;
            }
        }
        return dict;
    }

    // ------------------------------------------------------------------
    // Success-path tests
    // ------------------------------------------------------------------

    [Fact]
    public async Task GetRate_ParsesRateAndSendsExpectedQuery()
    {
        var (client, handler) = MakeClient();
        handler.EnqueueOk(@"{""rate"": 0.9321}");

        var rate = await client.GetRateAsync("usd", "eur");

        Assert.Equal(0.9321m, rate);
        var url = handler.LastRequest.RequestUri!;
        Assert.EndsWith("/api/rates", url.AbsolutePath);
        var q = QueryOf(handler.LastRequest);
        Assert.Equal("USD", q["from"]);
        Assert.Equal("EUR", q["to"]);
        Assert.Equal(TestKey, q["api_key"]);
    }

    [Fact]
    public async Task GetRate_AcceptsStringRateBody()
    {
        var (client, handler) = MakeClient();
        handler.EnqueueOk(@"{""rate"": ""0.9321""}");

        var rate = await client.GetRateAsync("USD", "EUR");

        Assert.Equal(0.9321m, rate);
    }

    [Fact]
    public async Task GetAllRates_ParsesRatesMap()
    {
        var (client, handler) = MakeClient();
        handler.EnqueueOk(@"{""rates"": {""EUR"": 0.9, ""GBP"": 0.8}}");

        var rates = await client.GetAllRatesAsync("USD");

        Assert.Equal(0.9m, rates["EUR"]);
        Assert.Equal(0.8m, rates["GBP"]);
    }

    [Fact]
    public async Task Convert_ReturnsResult()
    {
        var (client, handler) = MakeClient();
        handler.EnqueueOk(@"{""result"": 93.21}");

        var amount = await client.ConvertAsync(100m, "USD", "EUR");

        Assert.Equal(93.21m, amount);
        var q = QueryOf(handler.LastRequest);
        Assert.Equal("100", q["amount"]);
        Assert.Equal("USD", q["from"]);
        Assert.Equal("EUR", q["to"]);
    }

    [Fact]
    public async Task GetSupportedCurrencies_ReturnsList()
    {
        var (client, handler) = MakeClient();
        handler.EnqueueOk(@"{""currencies"": [""USD"", ""EUR"", ""GBP"", ""BTC""]}");

        var currencies = await client.GetSupportedCurrenciesAsync();

        Assert.Equal(new[] { "USD", "EUR", "GBP", "BTC" }, currencies.ToArray());
    }

    [Fact]
    public async Task GetHistoricalRate_SendsDate()
    {
        var (client, handler) = MakeClient();
        handler.EnqueueOk(@"{""rate"": 0.8412}");

        var rate = await client.GetHistoricalRateAsync("2024-01-01", "USD", "EUR");

        Assert.Equal(0.8412m, rate);
        var q = QueryOf(handler.LastRequest);
        Assert.Equal("2024-01-01", q["date"]);
    }

    [Fact]
    public async Task GetTimeSeries_JoinsCurrenciesAndReturnsData()
    {
        var (client, handler) = MakeClient();
        handler.EnqueueOk(@"{""data"": {""2024-01-01"": {""EUR"": 0.90}, ""2024-01-02"": {""EUR"": 0.91}}}");

        var series = await client.GetTimeSeriesAsync(
            "2024-01-01", "2024-01-02",
            @base: "USD",
            currencies: new[] { "eur" });

        Assert.Equal(0.90m, series["2024-01-01"]["EUR"]);
        Assert.Equal(0.91m, series["2024-01-02"]["EUR"]);
        var q = QueryOf(handler.LastRequest);
        Assert.Equal("EUR", q["currencies"]);
    }

    [Fact]
    public async Task GetHistoricalLimits_ParsesStructure()
    {
        var (client, handler) = MakeClient();
        handler.EnqueueOk(
            @"{""total_currencies"": 2, ""currencies"": {""USD"": {""earliest_date"": ""1999-01-01"", ""latest_date"": ""2026-04-20""}, ""EUR"": {""earliest_date"": ""1999-01-01"", ""latest_date"": ""2026-04-20""}}}");

        var limits = await client.GetHistoricalLimitsAsync();

        Assert.Equal(2, limits.TotalCurrencies);
        Assert.Equal("1999-01-01", limits.Currencies["USD"].EarliestDate);
    }

    [Fact]
    public async Task GetVatRate_ForCountry_ParsesVatData()
    {
        var (client, handler) = MakeClient();
        handler.EnqueueOk(
            @"{""country"": ""DE"", ""vat_data"": {""country_code"": ""DE"", ""country_name"": ""Germany"", ""vat_rate"": 19.0}}");

        var resp = await client.GetVatRateAsync("de");

        Assert.Equal("DE", resp.Country);
        Assert.Equal("DE", resp.VatData.CountryCode);
        Assert.Equal("Germany", resp.VatData.CountryName);
        Assert.Equal(19.0m, resp.VatData.VatRateValue);
        var q = QueryOf(handler.LastRequest);
        Assert.Equal("DE", q["country"]);
    }

    [Fact]
    public async Task GetVatRates_AllCountries_ParsesMap()
    {
        var (client, handler) = MakeClient();
        handler.EnqueueOk(
            @"{""date"": ""2026-01-22"", ""total_countries"": 2, ""vat_rates"": {""DE"": {""country_code"": ""DE"", ""country_name"": ""Germany"", ""vat_rate"": 19.0}, ""FR"": {""country_code"": ""FR"", ""country_name"": ""France"", ""vat_rate"": 20.0}}}");

        var resp = await client.GetVatRatesAsync();

        Assert.Equal(2, resp.TotalCountries);
        Assert.Equal("2026-01-22", resp.Date);
        Assert.Equal(19.0m, resp.VatRates["DE"].VatRateValue);
        Assert.Equal("France", resp.VatRates["FR"].CountryName);
    }

    // ------------------------------------------------------------------
    // Error-path tests
    // ------------------------------------------------------------------

    [Fact]
    public async Task HistoricalRate_ReturnsApiExceptionOn403()
    {
        var (client, handler) = MakeClient();
        handler.Enqueue(HttpStatusCode.Forbidden,
            @"{""error"": ""Historical data access requires a Pro subscription""}");

        var ex = await Assert.ThrowsAsync<ApiException>(
            () => client.GetHistoricalRateAsync("2024-01-01", "USD", "EUR"));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task AuthenticationException_On401()
    {
        var (client, handler) = MakeClient();
        handler.Enqueue(HttpStatusCode.Unauthorized, string.Empty);

        await Assert.ThrowsAsync<AuthenticationException>(
            () => client.GetRateAsync("USD", "EUR"));
    }

    [Fact]
    public async Task RateLimitException_On429()
    {
        var (client, handler) = MakeClient();
        handler.Enqueue(HttpStatusCode.TooManyRequests, string.Empty);

        await Assert.ThrowsAsync<RateLimitException>(
            () => client.GetRateAsync("USD", "EUR"));
    }

    [Fact]
    public async Task InvalidCurrencyException_On404()
    {
        var (client, handler) = MakeClient();
        handler.Enqueue(HttpStatusCode.NotFound, string.Empty);

        await Assert.ThrowsAsync<InvalidCurrencyException>(
            () => client.GetRateAsync("USD", "ZZZ"));
    }

    [Fact]
    public async Task ApiKey_IsAlwaysIncluded()
    {
        var (client, handler) = MakeClient();
        handler.EnqueueOk(@"{""currencies"": []}");

        await client.GetSupportedCurrenciesAsync();

        var q = QueryOf(handler.LastRequest);
        Assert.Equal(TestKey, q["api_key"]);
    }

    [Fact]
    public async Task AcceptHeader_IsAlwaysJson()
    {
        var (client, handler) = MakeClient();
        handler.EnqueueOk(@"{""currencies"": []}");

        await client.GetSupportedCurrenciesAsync();

        var accept = handler.LastRequest.Headers.Accept;
        Assert.Contains(accept, a => a.MediaType == "application/json");
    }
}
