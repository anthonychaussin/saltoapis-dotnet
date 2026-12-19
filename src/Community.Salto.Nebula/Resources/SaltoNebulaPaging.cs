using Community.Salto.Sdk.Abstractions.Paging;

namespace Community.Salto.Nebula.Resources;

public static class SaltoNebulaPaging
{
    public static IAsyncEnumerable<T> EnumerateAsync<T>(
        Func<SaltoNebulaPageRequest?, CancellationToken, Task<SaltoListResult<T>>> listPage,
        SaltoNebulaPageRequest? initialPage = null,
        CancellationToken cancellationToken = default) =>
        SaltoTokenPaging.EnumeratePagesAsync(
            (page, ct) => listPage(SaltoNebulaPageRequest.FromShared(page), ct),
            initialPage?.ToShared(),
            cancellationToken);
}