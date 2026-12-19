namespace Community.Salto.Sdk.Abstractions.Paging;

/// <summary>Helpers for page-token based list APIs.</summary>
public static class SaltoTokenPaging
{
    /// <summary>
    /// Enumerates all items by following <see cref="SaltoListResult{T}.NextPageToken"/> until exhausted.
    /// </summary>
    public static async IAsyncEnumerable<T> EnumeratePagesAsync<T>(
        Func<SaltoPageRequest?, CancellationToken, Task<SaltoListResult<T>>> listPage,
        SaltoPageRequest? initialPage = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(listPage);

        var pageSize = initialPage?.PageSize;
        string? token = initialPage?.PageToken;
        var filter = initialPage?.Filter;

        while (true)
        {
            var page = await listPage(
                new SaltoPageRequest { PageSize = pageSize, PageToken = token, Filter = filter },
                cancellationToken).ConfigureAwait(false);

            foreach (var item in page.Items)
            {
                yield return item;
            }

            if (string.IsNullOrEmpty(page.NextPageToken))
            {
                yield break;
            }

            if (string.Equals(page.NextPageToken, token, StringComparison.Ordinal))
            {
                yield break;
            }

            token = page.NextPageToken;
        }
    }
}