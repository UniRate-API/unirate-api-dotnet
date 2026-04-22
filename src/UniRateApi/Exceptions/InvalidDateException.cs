namespace UniRateApi.Exceptions;

/// <summary>
/// Thrown when the API returns HTTP 400 (invalid request parameters, e.g. malformed date).
/// </summary>
public class InvalidDateException : UniRateException
{
    public InvalidDateException(string message = "Invalid request parameters") : base(message) { }
}
