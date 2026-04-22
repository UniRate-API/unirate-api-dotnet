namespace UniRateApi.Exceptions;

/// <summary>
/// Thrown when the API returns HTTP 401 (missing or invalid API key).
/// </summary>
public class AuthenticationException : UniRateException
{
    public AuthenticationException(string message = "Missing or invalid API key") : base(message) { }
}
