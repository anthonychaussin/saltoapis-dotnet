using Community.Salto.Sdk.Abstractions.Paging;

namespace Community.Salto.Sdk.Abstractions.Tests;

public sealed class SaltoTokenPagingTests
{
    [Fact]
    public async Task EnumeratePagesAsync_follows_next_page_token()
    {
        var calls = 0;
        async Task<SaltoListResult<int>> ListPage(SaltoPageRequest? page, CancellationToken _)
        {
            calls++;
            return calls switch
            {
                1 => new SaltoListResult<int> { Items = new[] { 1, 2 }, NextPageToken = "t2" },
                2 => new SaltoListResult<int> { Items = new[] { 3 }, NextPageToken = null },
                _ => throw new InvalidOperationException(),
            };
        }

        var items = new List<int>();
        await foreach (var i in SaltoTokenPaging.EnumeratePagesAsync(ListPage))
        {
            items.Add(i);
        }

        Assert.Equal([1, 2, 3], items);
        Assert.Equal(2, calls);
    }
}