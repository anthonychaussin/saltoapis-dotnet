using Community.Saltoapis.Space.Results;

namespace Community.Saltoapis.Space.Resources;

/// <summary>
/// Shared helpers for paging through Salto Space list endpoints.
/// </summary>
public static class SaltoSpacePaging
{
    /// <summary>
    /// Enumerates all items by following cursor-based <c>*/Filtered</c> pages until exhausted.
    /// </summary>
    public static async IAsyncEnumerable<T> EnumerateFilteredAsync<T>(
        Func<SaltoSpacePageRequest?, CancellationToken, Task<SaltoSpaceListResult<T>>> listPage,
        Func<T, string?> getCursorId,
        SaltoSpacePageRequest? initialPage = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(listPage);
        ArgumentNullException.ThrowIfNull(getCursorId);

        var pageSize = initialPage?.MaxCount;
        string? cursor = initialPage?.StartingAfterId;

        while (true)
        {
            var page = await listPage(
                new SaltoSpacePageRequest { MaxCount = pageSize, StartingAfterId = cursor },
                cancellationToken).ConfigureAwait(false);

            if (page.Items.Count == 0)
            {
                yield break;
            }

            foreach (var item in page.Items)
            {
                yield return item;
            }

            if (pageSize is null or <= 0 || page.Items.Count < pageSize)
            {
                yield break;
            }

            var lastId = getCursorId(page.Items[^1]);
            if (string.IsNullOrWhiteSpace(lastId) || string.Equals(lastId, cursor, StringComparison.Ordinal))
            {
                yield break;
            }

            cursor = lastId;
        }
    }

    /// <summary>
    /// Enumerates items from a single list response (no cursor paging).
    /// </summary>
    public static async IAsyncEnumerable<T> EnumerateOnceAsync<T>(
        Func<CancellationToken, Task<SaltoSpaceListResult<T>>> listAll,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(listAll);

        var result = await listAll(cancellationToken).ConfigureAwait(false);
        foreach (var item in result.Items)
        {
            yield return item;
        }
    }
}