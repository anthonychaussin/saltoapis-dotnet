using Community.Saltoapis.Space.Generated.Models;

namespace Community.Saltoapis.Space.Exceptions;

/// <summary>
/// Maps Kiota / RFC 7807 errors to <see cref="SaltoSpaceApiException"/>.
/// </summary>
public static class SaltoSpaceExceptionMapping
{
    /// <summary>
    /// Converts a <see cref="ProblemDetails"/> instance from the OpenAPI spec into <see cref="SaltoSpaceApiException"/>.
    /// </summary>
    public static SaltoSpaceApiException FromProblemDetails(ProblemDetails problem)
    {
        ArgumentNullException.ThrowIfNull(problem);

        var status = problem.Status ?? 0;
        var message = problem.Detail
                      ?? problem.Title
                      ?? problem.Message
                      ?? "Salto Space API error.";

        return new SaltoSpaceApiException(
            message,
            status,
            responseBody: problem.Instance,
            errorCode: problem.Type);
    }

    /// <summary>
    /// Attempts to map an exception thrown by Kiota or this SDK to <see cref="SaltoSpaceApiException"/>.
    /// </summary>
    public static bool TryMap(Exception exception, out SaltoSpaceApiException apiException)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is SaltoSpaceApiException existing)
        {
            apiException = existing;
            return true;
        }

        if (exception is ProblemDetails problem)
        {
            apiException = FromProblemDetails(problem);
            return true;
        }

        if (exception.InnerException is not null && TryMap(exception.InnerException, out apiException))
        {
            return true;
        }

        apiException = null!;
        return false;
    }
}