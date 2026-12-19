namespace Community.Saltoapis.Space.Results;

internal static class SaltoSpaceResponseMapper
{
    public static SaltoSpaceListResult<T> FromList<T>(bool? success, string? message, IList<T>? data) =>
        new()
        {
            Items = data is { Count: > 0 } ? [.. data] : Array.Empty<T>(),
            Success = success,
            Message = message,
        };

    public static SaltoSpaceResult<T> FromItem<T>(bool? success, string? message, T? data) =>
        new()
        {
            Value = data,
            Success = success,
            Message = message,
        };

    public static SaltoSpaceOperationResult FromBase(bool? success, string? message) =>
        new()
        {
            Success = success,
            Message = message,
        };
}