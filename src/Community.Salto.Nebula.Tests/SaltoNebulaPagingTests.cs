using Community.Salto.Nebula.Resources;
using Community.Salto.Sdk.Abstractions.Paging;

namespace Community.Salto.Nebula.Tests;

public sealed class SaltoNebulaPagingTests
{
    [Fact]
    public void PageRequest_round_trips_through_shared_model()
    {
        var original = new SaltoNebulaPageRequest
        {
            PageSize = 25,
            PageToken = "tk",
            Filter = "active",
        };

        var shared = original.ToShared();
        var roundTrip = SaltoNebulaPageRequest.FromShared(shared);

        Assert.NotNull(roundTrip);
        Assert.Equal(25, roundTrip.PageSize);
        Assert.Equal("tk", roundTrip.PageToken);
        Assert.Equal("active", roundTrip.Filter);
    }

    [Fact]
    public void FromShared_null_returns_null()
    {
        Assert.Null(SaltoNebulaPageRequest.FromShared(null));
    }

    [Fact]
    public async Task EnumerateAsync_pages_until_empty_token()
    {
        var calls = 0;
        var items = await SaltoNebulaPaging.EnumerateAsync<int>((_, _) =>
            {
                calls++;
                return Task.FromResult(calls switch
                {
                    1 => new SaltoListResult<int> { Items = [1, 2], NextPageToken = "t2" },
                    2 => new SaltoListResult<int> { Items = [3], NextPageToken = null },
                    _ => SaltoListResult<int>.Empty,
                });
            })
            .ToListAsync();

        Assert.Equal(2, calls);
        Assert.Equal([1, 2, 3], items);
    }
}