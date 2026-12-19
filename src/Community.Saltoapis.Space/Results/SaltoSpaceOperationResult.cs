namespace Community.Saltoapis.Space.Results;

/// <summary>
/// Operation result without a typed data payload (<see cref="Generated.Models.ResponseBase"/>).
/// </summary>
public sealed class SaltoSpaceOperationResult
{
    public bool? Success { get; init; }

    public string? Message { get; init; }
}