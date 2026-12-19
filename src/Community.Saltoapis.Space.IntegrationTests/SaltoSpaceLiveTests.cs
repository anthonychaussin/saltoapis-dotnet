using Community.Saltoapis.Space;
using Community.Saltoapis.Space.Resources;

namespace Community.Saltoapis.Space.IntegrationTests;

public sealed class SaltoSpaceLiveTests
{
    private static bool ShouldRun =>
        string.Equals(
            Environment.GetEnvironmentVariable("SALTO_RUN_INTEGRATION_TESTS"),
            "1",
            StringComparison.Ordinal)
        && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SALTO_CLIENT_ID"))
        && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SALTO_CLIENT_SECRET"));

    [Fact]
    public async Task List_doors_first_page()
    {
        if (!ShouldRun)
        {
            return;
        }

        await using var client = SaltoSpaceClient.CreateWithClientCredentials(
            Environment.GetEnvironmentVariable("SALTO_CLIENT_ID")!,
            Environment.GetEnvironmentVariable("SALTO_CLIENT_SECRET")!);

        var result = await client.V1.Doors.ListPageAsync(new SaltoSpacePageRequest { MaxCount = 5 });

        Assert.NotNull(result);
    }
}