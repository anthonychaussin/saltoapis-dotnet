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

        if ((direction & SyncDirection.EntraToSalto) != 0)
        {
            await SyncEntraToSaltoAsync(report, entra, saltoKey, existingSalto, groupIds, request.DryRun, direction, ct)
                .ConfigureAwait(false);
        }

        if ((direction & SyncDirection.SaltoToEntra) != 0 && existingSalto is not null)
        {
            await SyncSaltoToEntraAsync(report, entra, existingSalto, request.DryRun, direction, ct).ConfigureAwait(false);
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
        var direction = request.Direction ?? _options.DefaultDirection;
        var seenSaltoKeys = new HashSet<string>(StringComparer.Ordinal);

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
                    var sub = await SyncUserAsync(new SyncUserRequest
                    {
                        EntraUserSnapshot = change,
                        DryRun = request.DryRun,
                        Direction = direction,
                    }, ct).ConfigureAwait(false);
                    MergeReports(report, sub);
                    if (!string.IsNullOrEmpty(change.ObjectId.ToString()))
                    {
                        var key = await _correlation.TryGetSaltoKeyAsync(change.ObjectId, ct).ConfigureAwait(false)
                            ?? ResolveSaltoKey(change.ObjectId);
                        seenSaltoKeys.Add(key);
                    }
                }

                deltaLink = page.DeltaLink ?? page.NextLink;
                if (page.DeltaLink is not null)
                {
                    if (!request.DryRun && _checkpoint is not null)
                    {
                        await _checkpoint.SaveAsync(_options.CheckpointScopeKey, new SyncCheckpoint
                        {
                            EntraDeltaLink = page.DeltaLink,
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
                var sub = await SyncUserAsync(new SyncUserRequest
                {
                    EntraUserSnapshot = entra,
                    DryRun = request.DryRun,
                    Direction = direction,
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
                if (saltoUser.SaltoKey is null || seenSaltoKeys.Contains(saltoUser.SaltoKey))
                {
                    continue;
                }

                var linked = saltoUser.EntraObjectId
                    ?? await _correlation.TryGetEntraObjectIdAsync(saltoUser.SaltoKey, ct).ConfigureAwait(false);

                if (linked is null)
                {
                    report.UnlinkedSaltoUsers.Add(saltoUser.SaltoKey);
                    await HandleOrphanAsync(report, saltoUser, request.DryRun, ct).ConfigureAwait(false);
                }
            }
        }

        return report;
    }

    private async Task HandleOrphanAsync(
        SyncReport report,
        CanonicalUser saltoUser,
        bool dryRun,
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
            case OrphanPolicy.ReportOnly:
            case OrphanPolicy.ImportToEntra:
                report.Add(new SyncEntryDetail
                {
                    SaltoKey = saltoUser.SaltoKey,
                    Outcome = SyncActionOutcome.Skipped,
                    Message = $"Orphan Salto user ({_options.OrphanPolicy}).",
                });
                break;
        }
    }

    private async Task SyncEntraToSaltoAsync(
        SyncReport report,
        EntraUserSnapshot entra,
        string saltoKey,
        CanonicalUser? existingSalto,
        IReadOnlyList<Guid> groupIds,
        bool dryRun,
        SyncDirection direction,
        CancellationToken ct)
    {
        if (entra.Deleted)
        {
            await ApplyLifecycleAsync(report, entra, saltoKey, deleted: true, dryRun, ct).ConfigureAwait(false);
            return;
        }

        if (!entra.AccountEnabled)
        {
            await ApplyLifecycleAsync(report, entra, saltoKey, deleted: false, dryRun, ct).ConfigureAwait(false);
        }

        var desired = existingSalto ?? new CanonicalUser
        {
            EntraObjectId = entra.ObjectId,
            SaltoKey = saltoKey,
        };

        CanonicalFieldMapper.ApplyEntraProfileToCanonical(desired, entra, _options.FieldMappings, direction);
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
                Message = "Dry-run: would upsert user profile/access.",
            });
        }
        else
        {
            var write = await _salto.UpsertUserAsync(
                desired,
                new SaltoUpsertOptions { IsCreate = existingSalto is null },
                ct).ConfigureAwait(false);

            if (_options.SyncAccess && desired.Access.Count > 0)
            {
                await _salto.ApplyAccessAsync(write.SaltoKey, desired.Access.ToList(), ct).ConfigureAwait(false);
            }

            if (_options.SyncPhotos && _salto.Product == SaltoProduct.Nebula)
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
    }

    private async Task SyncSaltoToEntraAsync(
        SyncReport report,
        EntraUserSnapshot entra,
        CanonicalUser salto,
        bool dryRun,
        SyncDirection direction,
        CancellationToken ct)
    {
        var patched = new EntraUserSnapshot
        {
            ObjectId = entra.ObjectId,
            Profile = new UserProfile
            {
                GivenName = entra.Profile.GivenName,
                FamilyName = entra.Profile.FamilyName,
                DisplayName = entra.Profile.DisplayName,
                Title = entra.Profile.Title,
                Email = entra.Profile.Email,
                MobilePhone = entra.Profile.MobilePhone,
                BusinessPhone = entra.Profile.BusinessPhone,
            },
        };

        CanonicalFieldMapper.ApplyCanonicalProfileToEntra(patched, salto, _options.FieldMappings, direction);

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

        // Entra write path is host-specific beyond Graph read; integrators extend EntraDirectory adapter.
        report.Add(new SyncEntryDetail
        {
            EntraObjectId = entra.ObjectId,
            SaltoKey = salto.SaltoKey,
            Outcome = SyncActionOutcome.Skipped,
            Message = "Salto→Entra profile write requires Graph User.ReadWrite scopes in EntraDirectory implementation.",
        });

        await Task.CompletedTask;
    }

    private async Task ApplyLifecycleAsync(
        SyncReport report,
        EntraUserSnapshot entra,
        string saltoKey,
        bool deleted,
        bool dryRun,
        CancellationToken ct)
    {
        var action = deleted ? _options.Lifecycle.WhenEntraDeleted : _options.Lifecycle.WhenEntraDisabled;
        if (action == LifecycleAction.NoOp)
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
            if (_options.PhotoMissingPolicy == PhotoMissingPolicy.ClearInSalto && !dryRun)
            {
                // Clearing photo would require FieldMask update — left to Nebula adapter extension.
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