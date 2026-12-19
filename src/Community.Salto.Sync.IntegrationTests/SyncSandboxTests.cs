namespace Community.Salto.Sync.IntegrationTests;

/// <summary>
/// Opt-in sandbox tests — set <c>SALTO_RUN_INTEGRATION_TESTS=1</c> and configure Entra/Salto secrets in CI.
/// </summary>
public sealed class SyncSandboxTests
{
    [Fact]
    public void Integration_tests_require_explicit_opt_in()
    {
        var enabled = string.Equals(
            Environment.GetEnvironmentVariable("SALTO_RUN_INTEGRATION_TESTS"),
            "1",
            StringComparison.Ordinal);

        Assert.False(enabled, "Sandbox sync tests are not yet wired; opt-in placeholder only.");
    }
}