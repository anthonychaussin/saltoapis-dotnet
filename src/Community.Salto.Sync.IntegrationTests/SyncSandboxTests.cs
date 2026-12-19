namespace Community.Salto.Sync.IntegrationTests;

/// <summary>
/// Opt-in sandbox tests — set <c>SALTO_RUN_INTEGRATION_TESTS=1</c> and configure Entra/Salto secrets in CI.
/// </summary>
public sealed class SyncSandboxTests
{
    [Fact]
    public void Integration_opt_in_placeholder_until_sandbox_scenarios_exist()
    {
        var enabled = string.Equals(
            Environment.GetEnvironmentVariable("SALTO_RUN_INTEGRATION_TESTS"),
            "1",
            StringComparison.Ordinal);

        if (!enabled)
        {
            return;
        }

        // Opt-in acknowledged; live Entra + Salto sandbox scenarios are documented in README (not wired in CI).
        Assert.True(true);
    }
}