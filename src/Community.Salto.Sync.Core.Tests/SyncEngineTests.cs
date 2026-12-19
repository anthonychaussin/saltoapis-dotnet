using Community.Salto.Sync.Core.Abstractions;
using Community.Salto.Sync.Core.Api;
using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Directory;
using Community.Salto.Sync.Core.Engine;
using Community.Salto.Sync.Core.Model;
using Community.Salto.Sync.Core.Persistence;
using Moq;

namespace Community.Salto.Sync.Core.Tests;

public sealed class SyncEngineTests
{
    [Fact]
    public async Task SyncUserAsync_dry_run_entra_to_salto_reports_would_update()
    {
        var entraId = Guid.NewGuid();
        var entra = new EntraUserSnapshot
        {
            ObjectId = entraId,
            Profile = new UserProfile { GivenName = "Ada" },
        };

        var entraDir = new Mock<IEntraDirectory>();
        entraDir.Setup(d => d.GetUserGroupIdsAsync(entraId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());

        var saltoDir = new Mock<ISaltoDirectory>();
        saltoDir.Setup(d => d.Product).Returns(SaltoProduct.Space);
        saltoDir.Setup(d => d.GetUserAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CanonicalUser?)null);

        var options = new EntraSaltoSyncOptions { DefaultDirection = SyncDirection.EntraToSalto };
        var engine = new SyncEngine(options, entraDir.Object, saltoDir.Object, new InMemoryCorrelationProvider());

        var report = await engine.SyncUserAsync(new SyncUserRequest
        {
            EntraUserSnapshot = entra,
            DryRun = true,
        }, CancellationToken.None);

        Assert.Equal(1, report.Created);
        saltoDir.Verify(
            d => d.UpsertUserAsync(It.IsAny<CanonicalUser>(), It.IsAny<SaltoUpsertOptions>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}