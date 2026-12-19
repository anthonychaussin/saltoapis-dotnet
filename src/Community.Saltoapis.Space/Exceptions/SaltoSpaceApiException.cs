namespace Community.Saltoapis.Space.Exceptions;

/// <summary>
/// Thrown when the Salto Space API or OAuth token endpoint returns an error response.
/// </summary>
public sealed class SaltoSpaceApiException : Exception
{
    public SaltoSpaceApiException(
        string message,
        int statusCode,
        string? responseBody = null,
        string? errorCode = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
        ErrorCode = errorCode;
    }

    public int StatusCode { get; }

    public string? ResponseBody { get; }

    public string? ErrorCode { get; }
}