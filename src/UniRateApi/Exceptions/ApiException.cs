namespace UniRateApi.Exceptions;

/// <summary>
/// Thrown for HTTP status codes not mapped to a more specific exception. Includes
/// 403 (Pro-gated endpoint on free tier) and 503 (service unavailable).
/// </summary>
public class ApiException : UniRateException
{
    /// <summary>HTTP status code returned by the API.</summary>
    public int StatusCode { get; }

    /// <summary>Raw response body, or empty string if none.</summary>
    public string Body { get; }

    public ApiException(int statusCode, string body, string message)
        : base(message)
    {
        StatusCode = statusCode;
        Body = body ?? string.Empty;
    }

    public ApiException(int statusCode, string body)
        : this(statusCode, body, $"API error (status {statusCode}): {body}") { }
}
