using Community.Salto.Sync.Core.Abstractions;
using Community.Salto.Sync.Core.Api;
using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Conflicts;
using Community.Salto.Sync.Core.Directory;
using Community.Salto.Sync.Core.Engine;
using Community.Salto.Sync.Core.Mapping;
using Community.Salto.Sync.Core.Model;
using Community.Salto.Sync.Core.Persistence;
using Community.Salto.Sync.Core.Reports;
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

        var (engine, saltoDir) = CreateEngine(entraId, entra, existingSalto: null);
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

    [Fact]
    public async Task SyncUserAsync_manual_queue_records_conflict_without_writes()
    {
        var entraId = Guid.NewGuid();
        var entra = new EntraUserSnapshot
        {
            ObjectId = entraId,
            LastModified = DateTimeOffset.UtcNow,
            Profile = new UserProfile { GivenName = "Entra" },
        };

        var salto = new CanonicalUser
        {
            SaltoKey = "u1",
            Profile = new UserProfile { GivenName = "Salto" },
            FieldRevisions =
            {
                ["Profile.GivenName"] = new FieldRevision
                {
                    Source = FieldSource.Salto,
                    UpdatedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
                },
            },
        };

        var conflicts = new InMemoryConflictStore();
        var options = new EntraSaltoSyncOptions
        {
            DefaultDirection = SyncDirection.Bidirectional,
            ConflictPolicy = ConflictPolicy.ManualQueue,
            FieldMappings =
            [
                new FieldMappingEntry
                {
                    FieldPath = "Profile.GivenName",
                    Direction = FieldSyncDirection.Both,
                },
            ],
        };

        var (engine, saltoDir) = CreateEngine(entraId, entra, salto, options, conflicts: conflicts);
        var report = await engine.SyncUserAsync(new SyncUserRequest
        {
            EntraUserSnapshot = entra,
            DryRun = false,
            Direction = SyncDirection.Bidirectional,
        }, CancellationToken.None);

        Assert.Equal(1, report.Conflicts);
        saltoDir.Verify(
            d => d.UpsertUserAsync(It.IsAny<CanonicalUser>(), It.IsAny<SaltoUpsertOptions>(), It.IsAny<CancellationToken>()),
            Times.Never);

        var queued = await conflicts.ListAsync(CancellationToken.None).ToListAsync();
        Assert.Single(queued);
        Assert.Equal("Profile.GivenName", queued[0].FieldPath);
    }

    [Fact]
    public async Task SyncUserAsync_salto_to_entra_calls_update_user_profile()
    {
        var entraId = Guid.NewGuid();
        var entra = new EntraUserSnapshot
        {
            ObjectId = entraId,
            Profile = new UserProfile { GivenName = "Old" },
        };

        var salto = new CanonicalUser
        {
            SaltoKey = "u1",
            Profile = new UserProfile { GivenName = "New" },
        };

        var options = new EntraSaltoSyncOptions
        {
            DefaultDirection = SyncDirection.SaltoToEntra,
            FieldMappings =
            [
                new FieldMappingEntry
                {
                    FieldPath = "Profile.GivenName",
                    Direction = FieldSyncDirection.SaltoToEntra,
                },
            ],
        };

        var entraDir = new Mock<IEntraDirectory>();
        entraDir.Setup(d => d.GetUserGroupIdsAsync(entraId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());

        var saltoDir = new Mock<ISaltoDirectory>();
        saltoDir.Setup(d => d.Product).Returns(SaltoProduct.Space);
        saltoDir.Setup(d => d.GetUserAsync("entra:" + entraId.ToString("D"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(salto);

        var engine = new SyncEngine(options, entraDir.Object, saltoDir.Object, new InMemoryCorrelationProvider());

        await engine.SyncUserAsync(new SyncUserRequest
        {
            EntraUserSnapshot = entra,
            Direction = SyncDirection.SaltoToEntra,
        }, CancellationToken.None);

        entraDir.Verify(
            d => d.UpdateUserProfileAsync(entraId, It.Is<UserProfile>(p => p.GivenName == "New"), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SyncAllAsync_import_orphan_calls_entra_import()
    {
        var orphan = new CanonicalUser
        {
            SaltoKey = "orphan1",
            Profile = new UserProfile { Email = "orphan@contoso.com", GivenName = "O" },
        };

        var options = new EntraSaltoSyncOptions { OrphanPolicy = OrphanPolicy.ImportToEntra };

        var entraDir = new Mock<IEntraDirectory>();
        entraDir.Setup(d => d.QueryUsersAsync(It.IsAny<SyncUserFilter>(), It.IsAny<CancellationToken>()))
            .Returns(EmptyEntra());
        entraDir.Setup(d => d.ImportUserAsync(It.IsAny<UserProfile>(), "orphan@contoso.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());

        var saltoDir = new Mock<ISaltoDirectory>();
        saltoDir.Setup(d => d.Product).Returns(SaltoProduct.Space);
        saltoDir.Setup(d => d.ListUsersAsync(It.IsAny<SyncUserFilter>(), It.IsAny<CancellationToken>()))
            .Returns(ToAsyncEnumerable(orphan));

        var engine = new SyncEngine(options, entraDir.Object, saltoDir.Object, new InMemoryCorrelationProvider());

        var report = await engine.SyncAllAsync(new SyncAllRequest
        {
            UseEntraDelta = false,
            Direction = SyncDirection.EntraToSalto,
        }, CancellationToken.None);

        Assert.Contains("orphan1", report.UnlinkedSaltoUsers);
        entraDir.Verify(
            d => d.ImportUserAsync(orphan.Profile, "orphan@contoso.com", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SyncUserAsync_run_ledger_skips_duplicate_salto_upsert()
    {
        var entraId = Guid.NewGuid();
        var entra = new EntraUserSnapshot
        {
            ObjectId = entraId,
            Profile = new UserProfile { GivenName = "Ada" },
        };

        var ledger = new SyncRunLedger(Guid.NewGuid());
        var (engine, saltoDir) = CreateEngine(entraId, entra, existingSalto: null);
        saltoDir.Setup(d => d.UpsertUserAsync(It.IsAny<CanonicalUser>(), It.IsAny<SaltoUpsertOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SaltoWriteResult { SaltoKey = "entra:" + entraId.ToString("D"), Created = true });
        var request = new SyncUserRequest { EntraUserSnapshot = entra, RunLedger = ledger };

        await engine.SyncUserAsync(request, CancellationToken.None);
        await engine.SyncUserAsync(request, CancellationToken.None);

        saltoDir.Verify(
            d => d.UpsertUserAsync(It.IsAny<CanonicalUser>(), It.IsAny<SaltoUpsertOptions>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public void ProfileMergeEngine_source_per_field_prefers_configured_side()
    {
        var entraId = Guid.NewGuid();
        var plan = ProfileMergeEngine.Plan(
            Guid.NewGuid(),
            new EntraUserSnapshot
            {
                ObjectId = entraId,
                Profile = new UserProfile { Email = "a@entra.com" },
            },
            new CanonicalUser
            {
                SaltoKey = "k",
                Profile = new UserProfile { Email = "b@salto.com" },
            },
            new EntraSaltoSyncOptions
            {
                ConflictPolicy = ConflictPolicy.SourceWinsPerField,
                DefaultDirection = SyncDirection.Bidirectional,
                FieldMappings =
                [
                    new FieldMappingEntry
                    {
                        FieldPath = "Profile.Email",
                        Direction = FieldSyncDirection.Both,
                        ConflictSourcePreference = FieldSourcePreference.Salto,
                    },
                ],
            },
            SyncDirection.Bidirectional);

        var email = plan.Fields.Single(f => f.FieldPath == "Profile.Email");
        Assert.Equal(FieldMergeWinner.Salto, email.Winner);
        Assert.Equal("b@salto.com", email.ResolvedValue);
    }

    private static (SyncEngine engine, Mock<ISaltoDirectory> saltoDir) CreateEngine(
        Guid entraId,
        EntraUserSnapshot entra,
        CanonicalUser? existingSalto,
        EntraSaltoSyncOptions? options = null,
        IConflictStore? conflicts = null)
    {
        options ??= new EntraSaltoSyncOptions { DefaultDirection = SyncDirection.EntraToSalto };

        var entraDir = new Mock<IEntraDirectory>();
        entraDir.Setup(d => d.GetUserGroupIdsAsync(entraId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());

        var saltoDir = new Mock<ISaltoDirectory>();
        saltoDir.Setup(d => d.Product).Returns(SaltoProduct.Space);
        saltoDir.Setup(d => d.GetUserAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSalto);

        var engine = new SyncEngine(options, entraDir.Object, saltoDir.Object, new InMemoryCorrelationProvider(),
            conflicts: conflicts);
        return (engine, saltoDir);
    }

    private static async IAsyncEnumerable<EntraUserSnapshot> EmptyEntra()
    {
        await Task.CompletedTask;
        yield break;
    }

    private static async IAsyncEnumerable<CanonicalUser> ToAsyncEnumerable(CanonicalUser user)
    {
        yield return user;
        await Task.CompletedTask;
    }
}