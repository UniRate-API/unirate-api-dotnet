using System;
using System.Threading.Tasks;
using UniRateApi;

var apiKey = Environment.GetEnvironmentVariable("UNIRATE_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("Set UNIRATE_API_KEY in your environment. Get a free key at https://unirateapi.com");
    return 1;
}

using var client = new UniRateClient(apiKey);

Console.WriteLine("=== UniRate .NET example ===");

var rate = await client.GetRateAsync("USD", "EUR");
Console.WriteLine($"USD → EUR rate: {rate}");

var converted = await client.ConvertAsync(100m, "USD", "EUR");
Console.WriteLine($"100 USD = {converted} EUR");

var currencies = await client.GetSupportedCurrenciesAsync();
Console.WriteLine($"{currencies.Count} supported currencies (first 5): {string.Join(", ", System.Linq.Enumerable.Take(currencies, 5))}");

return 0;
