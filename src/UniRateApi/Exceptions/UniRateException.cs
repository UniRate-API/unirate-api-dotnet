using System;

namespace UniRateApi.Exceptions;

/// <summary>
/// Base exception type for all UniRate client errors.
/// </summary>
public class UniRateException : Exception
{
    public UniRateException(string message) : base(message) { }

    public UniRateException(string message, Exception innerException) : base(message, innerException) { }
}
