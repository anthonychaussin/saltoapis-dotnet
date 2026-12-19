using System.Security.Cryptography;
using System.Text;
using Community.Salto.Sync.Core.Abstractions;
using Community.Salto.Sync.Core.Api;
using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Conflicts;
using Community.Salto.Sync.Core.Directory;
using Community.Salto.Sync.Core.Mapping;
using Community.Salto.Sync.Core.Model;
using Community.Salto.Sync.Core.Persistence;
using Community.Salto.Sync.Core.Reports;

namespace Community.Salto.Sync.Core.Engine;

public sealed class SyncEngine
{
    private readonly EntraSaltoSyncOptions _options;
    private readonly IEntraDirectory _entra;
    private readonly ISaltoDirectory _salto;
    private readonly ICorrelationProvider _correlation;
    private readonly ISyncCheckpointProvider? _checkpoint;
    private readonly IConflictStore? _conflicts;

    public SyncEngine(
        EntraSaltoSyncOptions options,
        IEntraDirectory entra,
        ISaltoDirectory salto,
        ICorrelationProvider? correlation = null,
        ISyncCheckpointProvider? checkpoint = null,
        IConflictStore? conflicts = null)
    {
        _options = options;
        _entra = entra;
        _salto = salto;
        _correlation = correlation ?? NullCorrelationProvider.Instance;
        _checkpoint = checkpoint;
        _conflicts = conflicts;
    }

    public async Task<SyncReport> SyncUserAsync(SyncUserRequest request, CancellationToken ct)
    {
        var report = new SyncReport { DryRun = request.DryRun };
        var direction = request.Direction ?? _options.DefaultDirection;

        EntraUserSnapshot? entra = request.EntraUserSnapshot;
        if (entra is null)
        {
            if (request.EntraObjectId is not Guid objectId)
            {
                report.Add(new SyncEntryDetail
                {
                    Outcome = SyncActionOutcome.Failed,
                    Message = "EntraObjectId or EntraUserSnapshot is required.",
                });
                return report;
            }

            entra = await LoadEntraUserAsync(objectId, ct).ConfigureAwait(false);
            if (entra is null)
            {
                report.Add(new SyncEntryDetail
                {
                    EntraObjectId = objectId,
                    Outcome = SyncActionOutcome.Failed,
                    Message = "Entra user not found.",
                });
                return report;
            }
        }

        var groupIds = await _entra.GetUserGroupIdsAsync(entra.ObjectId, ct).ConfigureAwait(false);
        if (!await UserFilterEvaluator.IsEntraUserInScopeAsync(_options, groupIds, ct).ConfigureAwait(false))
        {
            report.Add(new SyncEntryDetail
            {
                EntraObjectId = entra.ObjectId,
                Outcome = SyncActionOutcome.Skipped,
                Message = "User outside configured Entra group filter.",
            });
            return report;
        }

        var saltoKey = request.SaltoKey
            ?? await _correlation.TryGetSaltoKeyAsync(entra.ObjectId, ct).ConfigureAwait(false)
            ?? ResolveSaltoKey(entra.ObjectId);

        CanonicalUser? existingSalto = await _salto.GetUserAsync(saltoKey, ct).ConfigureAwait(false);

        if (entra.Deleted)
        {
            await ApplyLifecycleAsync(
                report, entra, saltoKey, deleted: true, request.DryRun, request.RunLedger, ct).ConfigureAwait(false);
            return report;
        }

        if (!entra.AccountEnabled)
        {
            await ApplyLifecycleAsync(
                report, entra, saltoKey, deleted: false, request.DryRun, request.RunLedger, ct).ConfigureAwait(false);
        }

        var mergePlan = ProfileMergeEngine.Plan(report.RunId, entra, existingSalto, _options, direction);
        await RecordConflictsAsync(mergePlan, ct).ConfigureAwait(false);

        foreach (var conflict in mergePlan.Conflicts)
        {
            report.Add(new SyncEntryDetail
            {
                EntraObjectId = entra.ObjectId,
                SaltoKey = saltoKey,
                FieldPath = conflict.FieldPath,
                Outcome = SyncActionOutcome.Conflict,
                OldValue = conflict.SaltoValue,
                NewValue = conflict.EntraValue,
                Message = "Conflict queued (ManualQueue).",
            });
        }

        var writeSalto = (direction & SyncDirection.EntraToSalto) != 0;
        var writeEntra = (direction & SyncDirection.SaltoToEntra) != 0;

        if (writeSalto)
        {
            await ApplySaltoProfileAsync(
                report, entra, saltoKey, existingSalto, groupIds, mergePlan, request.DryRun, request.RunLedger, ct)
                .ConfigureAwait(false);
        }

        if (writeEntra && existingSalto is not null)
        {
            if (existingSalto.Lifecycle == LifecycleState.Blocked)
            {
                await ApplyWhenSaltoBlockedAsync(
                    report, entra, existingSalto.SaltoKey, request.DryRun, request.RunLedger, ct).ConfigureAwait(false);
            }

            await ApplyEntraProfileAsync(
                report, entra, existingSalto, mergePlan, request.DryRun, request.RunLedger, ct).ConfigureAwait(false);
        }

        if (!request.DryRun)
        {
            await _correlation.SaveAsync(new CorrelationRecord
            {
                EntraObjectId = entra.ObjectId,
                SaltoKey = saltoKey,
                SaltoProduct = _salto.Product,
                LastSyncAt = DateTimeOffset.UtcNow,
                LastKnownEntraEtag = entra.Etag,
            }, ct).ConfigureAwait(false);
        }

        return report;
    }

    public async Task<SyncReport> SyncAllAsync(SyncAllRequest request, CancellationToken ct)
    {
        var report = new SyncReport { DryRun = request.DryRun };
        var ledger = new SyncRunLedger(report.RunId);
        var direction = request.Direction ?? _options.DefaultDirection;
        var seenSaltoKeys = new HashSet<string>(StringComparer.Ordinal);
        var seenEntraIds = new HashSet<Guid>();

        if (request.UseEntraDelta && (direction & SyncDirection.EntraToSalto) != 0)
        {
            var checkpoint = _checkpoint is not null
                ? await _checkpoint.LoadAsync(_options.CheckpointScopeKey, ct).ConfigureAwait(false)
                : null;

            var deltaLink = checkpoint?.EntraDeltaLink;
            while (true)
            {
                var page = await _entra.GetUserChangesAsync(deltaLink, ct).ConfigureAwait(false);
                foreach (var change in page.Changes)
                {
                    seenEntraIds.Add(change.ObjectId);
                    var sub = await SyncUserAsync(new SyncUserRequest
                    {
                        EntraUserSnapshot = change,
                        DryRun = request.DryRun,
                        Direction = direction,
                        RunLedger = ledger,
                    }, ct).ConfigureAwait(false);
                    MergeReports(report, sub);
                    var key = await _correlation.TryGetSaltoKeyAsync(change.ObjectId, ct).ConfigureAwait(false)
                        ?? ResolveSaltoKey(change.ObjectId);
                    seenSaltoKeys.Add(key);
                }

                deltaLink = page.DeltaLink ?? page.NextLink;
                if (page.DeltaLink is not null)
                {
                    if (!request.DryRun && _checkpoint is not null)
                    {
                        await _checkpoint.SaveAsync(_options.CheckpointScopeKey, new SyncCheckpoint
                        {
                            EntraDeltaLink = page.DeltaLink,
                            SaltoSnapshotHash = checkpoint?.SaltoSnapshotHash,
                        }, ct).ConfigureAwait(false);
                    }

                    break;
                }

                if (string.IsNullOrEmpty(page.NextLink))
                {
                    break;
                }
            }
        }
        else
        {
            await foreach (var entra in _entra.QueryUsersAsync(UserFilterEvaluator.ToFilter(_options), ct)
                               .ConfigureAwait(false))
            {
                seenEntraIds.Add(entra.ObjectId);
                var sub = await SyncUserAsync(new SyncUserRequest
                {
                    EntraUserSnapshot = entra,
                    DryRun = request.DryRun,
                    Direction = direction,
                    RunLedger = ledger,
                }, ct).ConfigureAwait(false);
                MergeReports(report, sub);
                var key = await _correlation.TryGetSaltoKeyAsync(entra.ObjectId, ct).ConfigureAwait(false)
                    ?? ResolveSaltoKey(entra.ObjectId);
                seenSaltoKeys.Add(key);
            }
        }

        if (_options.OrphanPolicy != OrphanPolicy.Ignore)
        {
            await foreach (var saltoUser in _salto.ListUsersAsync(UserFilterEvaluator.ToFilter(_options), ct)
                               .ConfigureAwait(false))
            {
                if (saltoUser.SaltoKey is null)
                {
                    continue;
                }

                var linked = saltoUser.EntraObjectId
                    ?? await _correlation.TryGetEntraObjectIdAsync(saltoUser.SaltoKey, ct).ConfigureAwait(false);

                if (linked is not null)
                {
                    seenSaltoKeys.Add(saltoUser.SaltoKey);
                    continue;
                }

                report.UnlinkedSaltoUsers.Add(saltoUser.SaltoKey);
                await HandleOrphanAsync(report, saltoUser, request.DryRun, ledger, ct).ConfigureAwait(false);
            }
        }

        if (!request.DryRun && _checkpoint is not null)
        {
            var snapshotHash = ComputeSaltoSnapshotHash(seenSaltoKeys);
            var existing = await _checkpoint.LoadAsync(_options.CheckpointScopeKey, ct).ConfigureAwait(false);
            await _checkpoint.SaveAsync(_options.CheckpointScopeKey, new SyncCheckpoint
            {
                EntraDeltaLink = existing?.EntraDeltaLink,
                SaltoSnapshotHash = snapshotHash,
            }, ct).ConfigureAwait(false);
        }

        return report;
    }

    private async Task RecordConflictsAsync(ProfileMergePlan plan, CancellationToken ct)
    {
        if (_conflicts is null)
        {
            return;
        }

        foreach (var conflict in plan.Conflicts)
        {
            await _conflicts.RecordAsync(conflict, ct).ConfigureAwait(false);
        }
    }

    private async Task HandleOrphanAsync(
        SyncReport report,
        CanonicalUser saltoUser,
        bool dryRun,
        SyncRunLedger? ledger,
        CancellationToken ct)
    {
        switch (_options.OrphanPolicy)
        {
            case OrphanPolicy.DisableInSalto when saltoUser.SaltoKey is not null:
                if (!dryRun)
                {
                    await _salto.SetUserBlockedAsync(saltoUser.SaltoKey, blocked: true, ct).ConfigureAwait(false);
                }

                report.Add(new SyncEntryDetail
                {
                    SaltoKey = saltoUser.SaltoKey,
                    Outcome = SyncActionOutcome.Updated,
                    Message = "Orphan policy: disabled/blocked in Salto.",
                });
                break;

            case OrphanPolicy.ImportToEntra:
                if (saltoUser.SaltoKey is not null && ledger is not null
                    && !ledger.TryAcquireSalto(saltoUser.SaltoKey, SyncMutationAction.OrphanImport))
                {
                    report.Add(new SyncEntryDetail
                    {
                        SaltoKey = saltoUser.SaltoKey,
                        Outcome = SyncActionOutcome.Skipped,
                        Message = "Idempotent skip: OrphanImport.",
                    });
                    break;
                }

                var upn = saltoUser.Profile.Email
                    ?? _options.OrphanImportUserPrincipalNameFactory?.Invoke(saltoUser)
                    ?? (saltoUser.SaltoKey is not null
                        ? $"{saltoUser.SaltoKey.Replace('/', '_')}@salto-sync.import"
                        : null);

                if (string.IsNullOrWhiteSpace(upn))
                {
                    report.Add(new SyncEntryDetail
                    {
                        SaltoKey = saltoUser.SaltoKey,
                        Outcome = SyncActionOutcome.Failed,
                        Message = "ImportToEntra: unable to resolve userPrincipalName.",
                    });
                    break;
                }

                if (dryRun)
                {
                    report.Add(new SyncEntryDetail
                    {
                        SaltoKey = saltoUser.SaltoKey,
                        Outcome = SyncActionOutcome.Created,
                        Message = $"Dry-run: would import orphan to Entra as {upn}.",
                    });
                    break;
                }

                var entraId = await _entra.ImportUserAsync(saltoUser.Profile, upn, ct).ConfigureAwait(false);
                var saltoKey = saltoUser.SaltoKey!;
                await _correlation.SaveAsync(new CorrelationRecord
                {
                    EntraObjectId = entraId,
                    SaltoKey = saltoKey,
                    SaltoProduct = _salto.Product,
                    LastSyncAt = DateTimeOffset.UtcNow,
                }, ct).ConfigureAwait(false);

                report.Add(new SyncEntryDetail
                {
                    EntraObjectId = entraId,
                    SaltoKey = saltoKey,
                    Outcome = SyncActionOutcome.Created,
                    Message = "Orphan imported to Entra.",
                });
                break;

            case OrphanPolicy.ReportOnly:
                report.Add(new SyncEntryDetail
                {
                    SaltoKey = saltoUser.SaltoKey,
                    Outcome = SyncActionOutcome.Skipped,
                    Message = "Orphan Salto user (ReportOnly).",
                });
                break;
        }
    }

    private async Task ApplySaltoProfileAsync(
        SyncReport report,
        EntraUserSnapshot entra,
        string saltoKey,
        CanonicalUser? existingSalto,
        IReadOnlyList<Guid> groupIds,
        ProfileMergePlan mergePlan,
        bool dryRun,
        SyncRunLedger? ledger,
        CancellationToken ct)
    {
        if (!TryAcquireMutation(report, ledger, entra.ObjectId, SyncMutationAction.SaltoUpsert, saltoKey))
        {
            return;
        }

        var desired = existingSalto ?? new CanonicalUser
        {
            EntraObjectId = entra.ObjectId,
            SaltoKey = saltoKey,
        };

        var hasProfileChanges = mergePlan.Fields.Any(f =>
            f.Winner is FieldMergeWinner.Entra or FieldMergeWinner.Salto);

        if (!hasProfileChanges && !_options.SyncAccess)
        {
            return;
        }

        ProfileMergeEngine.ApplyToCanonical(desired, mergePlan);
        desired.Lifecycle = entra.AccountEnabled ? LifecycleState.Active : LifecycleState.Blocked;

        if (_options.SyncAccess)
        {
            desired.Access.Clear();
            foreach (var grant in ResolveAccessGrants(groupIds))
            {
                desired.Access.Add(grant);
            }
        }

        if (dryRun)
        {
            report.Add(new SyncEntryDetail
            {
                EntraObjectId = entra.ObjectId,
                SaltoKey = saltoKey,
                Outcome = existingSalto is null ? SyncActionOutcome.Created : SyncActionOutcome.Updated,
                Message = "Dry-run: would upsert Salto profile/access.",
            });
            return;
        }

        var write = await _salto.UpsertUserAsync(
            desired,
            new SaltoUpsertOptions { IsCreate = existingSalto is null },
            ct).ConfigureAwait(false);

        if (_options.SyncAccess && desired.Access.Count > 0
            && TryAcquireMutation(report, ledger, entra.ObjectId, SyncMutationAction.AccessApply, write.SaltoKey))
        {
            await _salto.ApplyAccessAsync(write.SaltoKey, desired.Access.ToList(), ct).ConfigureAwait(false);
        }

        if (_options.SyncPhotos && _salto.Product == SaltoProduct.Nebula
            && TryAcquireMutation(report, ledger, entra.ObjectId, SyncMutationAction.PhotoSync, write.SaltoKey))
        {
            await SyncPhotoAsync(entra, write.SaltoKey, dryRun: false, ct).ConfigureAwait(false);
        }

        report.Add(new SyncEntryDetail
        {
            EntraObjectId = entra.ObjectId,
            SaltoKey = write.SaltoKey,
            Outcome = write.Created ? SyncActionOutcome.Created : SyncActionOutcome.Updated,
        });
    }

    private async Task ApplyEntraProfileAsync(
        SyncReport report,
        EntraUserSnapshot entra,
        CanonicalUser salto,
        ProfileMergePlan mergePlan,
        bool dryRun,
        SyncRunLedger? ledger,
        CancellationToken ct)
    {
        var entraPatch = ProfileMergeEngine.BuildEntraPatch(mergePlan, entra.Profile);
        var changed = !ProfilesEqual(entra.Profile, entraPatch);

        if (!changed)
        {
            return;
        }

        if (!TryAcquireMutation(report, ledger, entra.ObjectId, SyncMutationAction.EntraProfilePatch, salto.SaltoKey))
        {
            return;
        }

        if (dryRun)
        {
            report.Add(new SyncEntryDetail
            {
                EntraObjectId = entra.ObjectId,
                SaltoKey = salto.SaltoKey,
                Outcome = SyncActionOutcome.Updated,
                Message = "Dry-run: would patch Entra profile from Salto.",
            });
            return;
        }

        await _entra.UpdateUserProfileAsync(entra.ObjectId, entraPatch, ct).ConfigureAwait(false);
        report.Add(new SyncEntryDetail
        {
            EntraObjectId = entra.ObjectId,
            SaltoKey = salto.SaltoKey,
            Outcome = SyncActionOutcome.Updated,
            Message = "Entra profile updated from Salto.",
        });
    }

    private static bool ProfilesEqual(UserProfile a, UserProfile b) =>
        a.GivenName == b.GivenName &&
        a.FamilyName == b.FamilyName &&
        a.DisplayName == b.DisplayName &&
        a.Title == b.Title &&
        a.Email == b.Email &&
        a.MobilePhone == b.MobilePhone &&
        a.BusinessPhone == b.BusinessPhone;

    private async Task ApplyLifecycleAsync(
        SyncReport report,
        EntraUserSnapshot entra,
        string saltoKey,
        bool deleted,
        bool dryRun,
        SyncRunLedger? ledger,
        CancellationToken ct)
    {
        var action = deleted ? _options.Lifecycle.WhenEntraDeleted : _options.Lifecycle.WhenEntraDisabled;
        if (action == LifecycleAction.NoOp)
        {
            return;
        }

        if (!TryAcquireMutation(report, ledger, entra.ObjectId, SyncMutationAction.LifecycleSalto, saltoKey))
        {
            return;
        }

        if (dryRun)
        {
            report.Add(new SyncEntryDetail
            {
                EntraObjectId = entra.ObjectId,
                SaltoKey = saltoKey,
                Outcome = SyncActionOutcome.Skipped,
                Message = $"Dry-run: lifecycle {action}.",
            });
            return;
        }

        switch (action)
        {
            case LifecycleAction.Delete:
                await _salto.DeleteUserAsync(saltoKey, ct).ConfigureAwait(false);
                break;
            case LifecycleAction.Ban:
            case LifecycleAction.Block:
                await _salto.SetUserBlockedAsync(saltoKey, blocked: true, ct).ConfigureAwait(false);
                break;
        }

        report.Add(new SyncEntryDetail
        {
            EntraObjectId = entra.ObjectId,
            SaltoKey = saltoKey,
            Outcome = SyncActionOutcome.Updated,
            Message = $"Lifecycle applied: {action}.",
        });
    }

    private async Task SyncPhotoAsync(EntraUserSnapshot entra, string saltoKey, bool dryRun, CancellationToken ct)
    {
        if (_salto.Product == SaltoProduct.Space)
        {
            return;
        }

        await using var stream = await _entra.GetUserPhotoAsync(entra.ObjectId, ct).ConfigureAwait(false);
        if (stream is null)
        {
            if (_options.PhotoMissingPolicy == PhotoMissingPolicy.ClearInSalto)
            {
                await _salto.ClearPhotoAsync(saltoKey, ct).ConfigureAwait(false);
            }

            return;
        }

        if (!dryRun)
        {
            var payload = new PhotoPayload
            {
                Content = stream,
                ContentType = "image/jpeg",
                ContentHash = entra.Photo?.ContentHash,
            };
            await _salto.UploadPhotoAsync(saltoKey, payload, ct).ConfigureAwait(false);
        }
    }

    private IEnumerable<AccessGrant> ResolveAccessGrants(IReadOnlyList<Guid> entraGroupIds)
    {
        foreach (var groupId in entraGroupIds)
        {
            if (!_options.AccessMapping.EntraGroupToSalto.TryGetValue(groupId, out var target))
            {
                continue;
            }

            var grantId = _salto.Product switch
            {
                SaltoProduct.Space => target.SpaceExtGroupId,
                SaltoProduct.Nebula => target.NebulaAccessRight,
                _ => null,
            };

            if (!string.IsNullOrWhiteSpace(grantId))
            {
                yield return new AccessGrant { GrantId = grantId };
            }
        }
    }

    private Task<EntraUserSnapshot?> LoadEntraUserAsync(Guid objectId, CancellationToken ct) =>
        _entra.GetUserAsync(objectId, ct);

    private string ResolveSaltoKey(Guid entraObjectId) =>
        _options.SaltoKeyFactory?.Invoke(entraObjectId)
        ?? (_options.CorrelateByEntraObjectIdAsSaltoKey ? $"entra:{entraObjectId:D}" : entraObjectId.ToString("D"));

    private async Task ApplyWhenSaltoBlockedAsync(
        SyncReport report,
        EntraUserSnapshot entra,
        string? saltoKey,
        bool dryRun,
        SyncRunLedger? ledger,
        CancellationToken ct)
    {
        var action = _options.Lifecycle.WhenSaltoBlocked;
        if (action == LifecycleAction.NoOp)
        {
            return;
        }

        if (!TryAcquireMutation(report, ledger, entra.ObjectId, SyncMutationAction.LifecycleEntra, saltoKey))
        {
            return;
        }

        if (dryRun)
        {
            report.Add(new SyncEntryDetail
            {
                EntraObjectId = entra.ObjectId,
                SaltoKey = saltoKey,
                Outcome = SyncActionOutcome.Skipped,
                Message = $"Dry-run: Salto blocked → Entra lifecycle {action}.",
            });
            return;
        }

        switch (action)
        {
            case LifecycleAction.Delete:
                await _entra.DeleteUserAsync(entra.ObjectId, ct).ConfigureAwait(false);
                break;
            case LifecycleAction.Ban:
            case LifecycleAction.Block:
                await _entra.SetAccountEnabledAsync(entra.ObjectId, enabled: false, ct).ConfigureAwait(false);
                break;
        }

        report.Add(new SyncEntryDetail
        {
            EntraObjectId = entra.ObjectId,
            SaltoKey = saltoKey,
            Outcome = SyncActionOutcome.Updated,
            Message = $"Salto blocked → Entra lifecycle {action}.",
        });
    }

    private static bool TryAcquireMutation(
        SyncReport report,
        SyncRunLedger? ledger,
        Guid entraObjectId,
        SyncMutationAction action,
        string? saltoKey)
    {
        if (ledger is null || ledger.TryAcquire(entraObjectId, action))
        {
            return true;
        }

        report.Add(new SyncEntryDetail
        {
            EntraObjectId = entraObjectId,
            SaltoKey = saltoKey,
            Outcome = SyncActionOutcome.Skipped,
            Message = $"Idempotent skip: {action}.",
        });
        return false;
    }

    private static string ComputeSaltoSnapshotHash(IEnumerable<string> saltoKeys)
    {
        var payload = string.Join('\n', saltoKeys.OrderBy(k => k, StringComparer.Ordinal));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }

    private static void MergeReports(SyncReport target, SyncReport source)
    {
        foreach (var d in source.Details)
        {
            target.Add(d);
        }

        foreach (var u in source.UnlinkedSaltoUsers)
        {
            target.UnlinkedSaltoUsers.Add(u);
        }
    }
}