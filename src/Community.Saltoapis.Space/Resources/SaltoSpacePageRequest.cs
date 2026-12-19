namespace Community.Saltoapis.Space.Resources;

/// <summary>
/// Common paging parameters for <c>*/Filtered</c> list endpoints.
/// </summary>
public sealed class SaltoSpacePageRequest
{
    /// <summary>Maximum number of items to return in one page.</summary>
    public int? MaxCount { get; init; }

    /// <summary>
    /// External id to start after (door, user, zone, or access-level group id depending on the resource).
    /// </summary>
    public string? StartingAfterId { get; init; }
}