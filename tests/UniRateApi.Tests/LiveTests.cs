using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace UniRateApi.Tests;

/// <summary>
/// Live integration tests that hit api.unirateapi.com.
///
/// Automatically skipped unless <c>UNIRATE_API_KEY</c> is set. Run with:
///
///   UNIRATE_API_KEY=your-key dotnet test
///
/// Only free-tier endpoints are covered here — rates, convert, currencies, vat.
/// Pro-gated endpoints (historical rates/timeseries/limits) return 403 on free
/// keys and are covered by mock tests instead.
/// </summary>
public class LiveTests
{
    private static string? ApiKey => Environment.GetEnvironmentVariable("UNIRATE_API_KEY");

    private static UniRateClient MakeClient()
    {
        Skip.IfNot(!string.IsNullOrEmpty(ApiKey), "UNIRATE_API_KEY not set");
        return new UniRateClient(ApiKey!);
    }

    [SkippableFact]
    public async Task LiveRate_UsdToEur()
    {
        using var client = MakeClient();
        var rate = await client.GetRateAsync("USD", "EUR");
        Assert.InRange(rate, 0m, 10m);
    }

    [SkippableFact]
    public async Task LiveAllRates_UsdBase()
    {
        using var client = MakeClient();
        var rates = await client.GetAllRatesAsync("USD");
        Assert.True(rates.ContainsKey("EUR"));
        Assert.True(rates.Count > 100);
    }

    [SkippableFact]
    public async Task LiveConvert_UsdToEur()
    {
        using var client = MakeClient();
        var result = await client.ConvertAsync(100m, "USD", "EUR");
        Assert.InRange(result, 0m, 1000m);
    }

    [SkippableFact]
    public async Task LiveSupportedCurrencies_IncludesUsdEur()
    {
        using var client = MakeClient();
        var currencies = await client.GetSupportedCurrenciesAsync();
        Assert.Contains("USD", currencies);
        Assert.Contains("EUR", currencies);
        Assert.True(currencies.Count > 100);
    }

    [SkippableFact]
    public async Task LiveVatForCountry_De()
    {
        using var client = MakeClient();
        var resp = await client.GetVatRateAsync("DE");
        Assert.Equal("DE", resp.VatData.CountryCode);
        Assert.Equal("Germany", resp.VatData.CountryName);
        Assert.Equal(19.0m, resp.VatData.VatRateValue);
    }

    [SkippableFact]
    public async Task LiveVatAllCountries()
    {
        using var client = MakeClient();
        var resp = await client.GetVatRatesAsync();
        Assert.True(resp.TotalCountries > 20);
        Assert.Equal("Germany", resp.VatRates["DE"].CountryName);
    }
}
