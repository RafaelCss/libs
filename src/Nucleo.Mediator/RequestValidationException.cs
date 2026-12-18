namespace Nucleo.Mediator;

/// <summary>A validation error for one property of a request.</summary>
/// <param name="PropertyName">The property name, or an empty string for errors about the whole request.</param>
/// <param name="ErrorMessage">The error message.</param>
public readonly record struct RequestValidationError(string PropertyName, string ErrorMessage);

/// <summary>
/// Thrown by validation behaviors when a request is invalid. <see cref="Errors"/> has the same shape as
/// ASP.NET Core's <c>ValidationProblemDetails.Errors</c>, so it maps directly to an HTTP 400 response.
/// </summary>
public class RequestValidationException : Exception
{
    /// <summary>Creates the exception from the failures of <paramref name="requestName"/>.</summary>
    public RequestValidationException(string requestName, IEnumerable<RequestValidationError> errors)
        : this(requestName, Group(errors))
    {
    }

    private RequestValidationException(string requestName, IReadOnlyDictionary<string, string[]> errors)
        : base(BuildMessage(requestName, errors))
    {
        RequestName = requestName;
        Errors = errors;
    }

    /// <summary>The name of the request type that failed validation.</summary>
    public string RequestName { get; }

    /// <summary>Error messages grouped by property name.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    private static Dictionary<string, string[]> Group(IEnumerable<RequestValidationError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return errors
            .GroupBy(e => e.PropertyName ?? string.Empty, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray(), StringComparer.Ordinal);
    }

    private static string BuildMessage(string requestName, IReadOnlyDictionary<string, string[]> errors)
    {
        var details = errors.SelectMany(e => e.Value.Select(m => string.IsNullOrEmpty(e.Key) ? m : $"{e.Key}: {m}"));
        return $"Validation failed for {requestName}: {string.Join("; ", details)}";
    }
}
