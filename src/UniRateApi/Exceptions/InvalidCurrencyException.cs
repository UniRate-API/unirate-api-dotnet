namespace UniRateApi.Exceptions;

/// <summary>
/// Thrown when the API returns HTTP 404 (unknown currency code or no data available).
/// </summary>
public class InvalidCurrencyException : UniRateException
{
    public InvalidCurrencyException(string message = "Currency not found or no data available") : base(message) { }
}
