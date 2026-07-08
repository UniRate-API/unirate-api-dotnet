# UniRate .NET Client

Official .NET client for the [UniRate API](https://unirateapi.com) — free, real-time and historical currency exchange rates plus VAT rates.

- 🔄 Real-time exchange rates between 170+ currencies (fiat + crypto)
- 📈 Historical rates back to 1999
- ⏰ Time-series ranges up to 5 years
- 💰 Currency conversion (current and historical)
- 🏛️ VAT rates for countries worldwide
- 🆓 Free tier, no credit card required
- ⚡ Modern .NET: `async`/`await`, `CancellationToken`, `System.Text.Json`
- 📦 Zero external dependencies — pure BCL

## Requirements

- .NET 10.0+ (LTS)

## Installation

```
dotnet add package UniRateApi
```

## Quick start

```csharp
using UniRateApi;

using var client = new UniRateClient("your-api-key");

// Current rate
var rate = await client.GetRateAsync("USD", "EUR");
Console.WriteLine($"USD → EUR: {rate}");

// Convert
var euros = await client.ConvertAsync(100m, "USD", "EUR");
Console.WriteLine($"100 USD = {euros} EUR");

// All supported currencies
var currencies = await client.GetSupportedCurrenciesAsync();
Console.WriteLine($"{currencies.Count} currencies supported");
```

Get a free API key at [https://unirateapi.com](https://unirateapi.com).

## API

### Current rates

```csharp
// Single pair
decimal rate = await client.GetRateAsync("USD", "EUR");

// All rates for a base
IReadOnlyDictionary<string, decimal> rates = await client.GetAllRatesAsync("USD");

// Convert an amount
decimal result = await client.ConvertAsync(100m, "USD", "EUR");

// Supported currency list
IReadOnlyList<string> codes = await client.GetSupportedCurrenciesAsync();
```

### Historical data

```csharp
// Rate on a specific date
var rate = await client.GetHistoricalRateAsync("2024-01-01", "USD", "EUR");

// All rates on a date
var rates = await client.GetAllHistoricalRatesAsync("2024-01-01", "USD");

// Convert using historical rate
var amount = await client.ConvertHistoricalAsync(100m, "USD", "EUR", "2024-01-01");

// Time series
var series = await client.GetTimeSeriesAsync(
    startDate: "2024-01-01",
    endDate:   "2024-01-07",
    @base:     "USD",
    currencies: new[] { "EUR", "GBP" });

// Available historical coverage per currency
var limits = await client.GetHistoricalLimitsAsync();
```

### VAT rates

```csharp
// All countries
var vatRates = await client.GetVatRatesAsync();

// Single country (ISO-3166 alpha-2 code)
var germany = await client.GetVatRateAsync("DE");
Console.WriteLine($"Germany VAT: {germany.VatData.VatRateValue}%");
```

## Error handling

All methods throw a subclass of `UniRateException`:

```csharp
using UniRateApi.Exceptions;

try
{
    var rate = await client.GetRateAsync("USD", "ZZZ");
}
catch (AuthenticationException) { /* invalid API key */ }
catch (InvalidCurrencyException) { /* unknown currency code */ }
catch (RateLimitException) { /* back off and retry */ }
catch (InvalidDateException) { /* bad date format */ }
catch (ApiException ex)
{
    // other HTTP error — ex.StatusCode, ex.Body
}
```

## Advanced — custom `HttpClient` / dependency injection

The client accepts an externally-owned `HttpClient`, which makes mocking trivial in tests:

```csharp
var handler = new MyMockHandler();  // custom HttpMessageHandler
var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.unirateapi.com") };
using var client = new UniRateClient("test-key", http);
```

This path is also the recommended one when using `IHttpClientFactory`.

## Rate limits

- **Currency endpoints:** standard rate limits apply
- **Historical endpoints:** 50 requests/hour on the free tier
- **VAT endpoints:** 1800 requests/hour on the free tier

## Related clients

- [unirate-api-python](https://github.com/UniRate-API/unirate-api-python) (PyPI: `unirate-api`)
- [unirate-api-nodejs](https://github.com/UniRate-API/unirate-api-nodejs) (npm: `unirate-api`)
- [unirate-api-swift](https://github.com/UniRate-API/unirate-api-swift)

<!-- unirate-ecosystem-footer:start -->
## UniRate ecosystem

UniRate ships official integrations for 40+ ecosystems, all maintained under the
[UniRate-API](https://github.com/UniRate-API) org.

**Core clients (9 languages)**
[Python](https://github.com/UniRate-API/unirate-api-python) ·
[Node.js / TypeScript](https://github.com/UniRate-API/unirate-api-nodejs) ·
[Go](https://github.com/UniRate-API/unirate-api-go) ·
[Rust](https://github.com/UniRate-API/unirate-api-rust) ·
[Java](https://github.com/UniRate-API/unirate-api-java) ·
[Ruby](https://github.com/UniRate-API/unirate-api-ruby) ·
[PHP](https://github.com/UniRate-API/unirate-api-php) ·
[.NET](https://github.com/UniRate-API/unirate-api-dotnet) ·
[Swift](https://github.com/UniRate-API/unirate-api-swift)

**JavaScript / TypeScript**
[React](https://github.com/UniRate-API/react-unirate) ·
[Next.js](https://github.com/UniRate-API/next-unirate) ·
[Remix](https://github.com/UniRate-API/remix-unirate) ·
[SvelteKit](https://github.com/UniRate-API/sveltekit-unirate) ·
[Vue](https://github.com/UniRate-API/vue-unirate) ·
[Angular](https://github.com/UniRate-API/angular-unirate) ·
[Nuxt](https://github.com/UniRate-API/nuxt-unirate) ·
[NestJS](https://github.com/UniRate-API/nestjs-unirate) ·
[tRPC](https://github.com/UniRate-API/trpc-unirate)

**Static-site generators**
[Astro](https://github.com/UniRate-API/astro-unirate) ·
[Eleventy](https://github.com/UniRate-API/eleventy-unirate) ·
[Hugo](https://github.com/UniRate-API/hugo-unirate) ·
[Jekyll](https://github.com/UniRate-API/jekyll-unirate)

**CMS & e-commerce**
[Wagtail](https://github.com/UniRate-API/wagtail-unirate) ·
[WordPress](https://github.com/UniRate-API/unirate-currency-converter) ·
[WooCommerce](https://github.com/UniRate-API/unirate-woocs) ·
[Drupal](https://github.com/UniRate-API/drupal-unirate) ·
[Strapi](https://github.com/UniRate-API/strapi-plugin-unirate) ·
[Medusa](https://github.com/UniRate-API/medusa-plugin-unirate) ·
[Symfony](https://github.com/UniRate-API/unirate-bundle) ·
[Laravel](https://github.com/UniRate-API/laravel-money-unirate) ·
[Directus](https://github.com/UniRate-API/directus-extension-unirate)

**Data, AI & backend**
[LangChain (Python)](https://github.com/UniRate-API/langchain-unirate) ·
[LangChain.js](https://github.com/UniRate-API/langchain-js-unirate) ·
[FastAPI](https://github.com/UniRate-API/fastapi-unirate) ·
[Flask](https://github.com/UniRate-API/flask-unirate) ·
[Django REST Framework](https://github.com/UniRate-API/djangorestframework-unirate) ·
[Apache Airflow](https://github.com/UniRate-API/airflow-provider-unirate) ·
[dbt](https://github.com/UniRate-API/dbt-unirate)

**Platform & tools**
[MCP server](https://github.com/UniRate-API/unirate-mcp) ·
[CLI](https://github.com/UniRate-API/unirate-cli) ·
[Cloudflare Workers](https://github.com/UniRate-API/cloudflare-workers-unirate) ·
[Home Assistant](https://github.com/UniRate-API/unirate-home-assistant) ·
[n8n](https://github.com/UniRate-API/n8n-nodes-unirate) ·
[Google Sheets](https://github.com/UniRate-API/unirate-sheets) ·
[VS Code](https://github.com/UniRate-API/vscode-unirate) ·
[Obsidian](https://github.com/UniRate-API/obsidian-currency)

**Money library bridges**
[money gem (Ruby)](https://github.com/UniRate-API/money-unirate-api) ·
[NodaMoney (.NET)](https://github.com/UniRate-API/UniRateApi.NodaMoney)

Get a free API key at [unirateapi.com](https://unirateapi.com).
<!-- unirate-ecosystem-footer:end -->

## License

MIT — see [LICENSE](LICENSE).