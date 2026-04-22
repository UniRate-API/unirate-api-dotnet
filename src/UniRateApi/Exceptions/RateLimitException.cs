namespace UniRateApi.Exceptions;

/// <summary>
/// Thrown when the API returns HTTP 429 (rate limit exceeded).
/// </summary>
public class RateLimitException : UniRateException
{
    public RateLimitException(string message = "Rate limit exceeded") : base(message) { }
}
