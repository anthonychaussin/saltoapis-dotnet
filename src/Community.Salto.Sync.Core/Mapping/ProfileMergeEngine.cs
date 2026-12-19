using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Conflicts;
using Community.Salto.Sync.Core.Directory;
using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Mapping;

public enum FieldMergeWinner
{
    None,
    Entra,
    Salto,
    Conflict,
}

public sealed class ProfileFieldMergePlan
{
    public required string FieldPath { get; init; }

    public FieldMergeWinner Winner { get; init; }

    public string? ResolvedValue { get; init; }
}

public sealed class ProfileMergePlan
{
    public required IReadOnlyList<ProfileFieldMergePlan> Fields { get; init; }

    public IReadOnlyList<SyncConflict> Conflicts { get; init; } = Array.Empty<SyncConflict>();

    public bool HasSaltoChanges =>
        Fields.Any(f => f.Winner is FieldMergeWinner.Entra or FieldMergeWinner.Salto && f.ResolvedValue is not null);

    public bool HasEntraChanges => HasSaltoChanges;
}

/// <summary>Plans profile field merges with configurable conflict policies.</summary>
public static class ProfileMergeEngine
{
    public static ProfileMergePlan Plan(
        Guid runId,
        EntraUserSnapshot entra,
        CanonicalUser? salto,
        EntraSaltoSyncOptions options,
        SyncDirection direction)
    {
        var conflicts = new List<SyncConflict>();
        var fields = new List<ProfileFieldMergePlan>();

        foreach (var map in options.FieldMappings)
        {
            var entraVal = ProfileFieldAccessor.Get(entra.Profile, map.FieldPath);
            var saltoVal = salto is null ? null : ProfileFieldAccessor.Get(salto.Profile, map.FieldPath);

            if (string.Equals(entraVal, saltoVal, StringComparison.Ordinal))
            {
                fields.Add(new ProfileFieldMergePlan
                {
                    FieldPath = map.FieldPath,
                    Winner = FieldMergeWinner.None,
                    ResolvedValue = entraVal,
                });
                continue;
            }

            var entraToSalto = IsActive(map.Direction, direction, entraToSalto: true);
            var saltoToEntra = IsActive(map.Direction, direction, entraToSalto: false);

            if (salto is null)
            {
                if (entraToSalto)
                {
                    fields.Add(new ProfileFieldMergePlan
                    {
                        FieldPath = map.FieldPath,
                        Winner = FieldMergeWinner.Entra,
                        ResolvedValue = entraVal,
                    });
                }

                continue;
            }

            if (entraToSalto && !saltoToEntra)
            {
                fields.Add(new ProfileFieldMergePlan
                {
                    FieldPath = map.FieldPath,
                    Winner = FieldMergeWinner.Entra,
                    ResolvedValue = entraVal,
                });
                continue;
            }

            if (saltoToEntra && !entraToSalto)
            {
                fields.Add(new ProfileFieldMergePlan
                {
                    FieldPath = map.FieldPath,
                    Winner = FieldMergeWinner.Salto,
                    ResolvedValue = saltoVal,
                });
                continue;
            }

            var winner = ResolveConflict(
                runId,
                entra,
                salto,
                map,
                options,
                entraVal,
                saltoVal,
                conflicts);

            fields.Add(new ProfileFieldMergePlan
            {
                FieldPath = map.FieldPath,
                Winner = winner,
                ResolvedValue = winner switch
                {
                    FieldMergeWinner.Entra => entraVal,
                    FieldMergeWinner.Salto => saltoVal,
                    _ => null,
                },
            });
        }

        return new ProfileMergePlan { Fields = fields, Conflicts = conflicts };
    }

    public static void ApplyToCanonical(CanonicalUser target, ProfileMergePlan plan)
    {
        foreach (var field in plan.Fields)
        {
            if (field.Winner is FieldMergeWinner.None or FieldMergeWinner.Conflict)
            {
                continue;
            }

            ProfileFieldAccessor.Set(target.Profile, field.FieldPath, field.ResolvedValue);
            target.FieldRevisions[field.FieldPath] = new FieldRevision
            {
                Source = field.Winner == FieldMergeWinner.Entra ? FieldSource.Entra : FieldSource.Salto,
                UpdatedAt = DateTimeOffset.UtcNow,
            };
        }
    }

    public static UserProfile BuildEntraPatch(ProfileMergePlan plan, UserProfile currentEntra)
    {
        var patch = new UserProfile
        {
            GivenName = currentEntra.GivenName,
            FamilyName = currentEntra.FamilyName,
            DisplayName = currentEntra.DisplayName,
            Title = currentEntra.Title,
            Email = currentEntra.Email,
            MobilePhone = currentEntra.MobilePhone,
            BusinessPhone = currentEntra.BusinessPhone,
        };

        foreach (var field in plan.Fields)
        {
            if (field.Winner != FieldMergeWinner.Salto || field.ResolvedValue is null)
            {
                continue;
            }

            ProfileFieldAccessor.Set(patch, field.FieldPath, field.ResolvedValue);
        }

        return patch;
    }

    private static FieldMergeWinner ResolveConflict(
        Guid runId,
        EntraUserSnapshot entra,
        CanonicalUser salto,
        FieldMappingEntry map,
        EntraSaltoSyncOptions options,
        string? entraVal,
        string? saltoVal,
        List<SyncConflict> conflicts)
    {
        switch (options.ConflictPolicy)
        {
            case ConflictPolicy.SourceWinsPerField when map.ConflictSourcePreference is { } pref:
                return pref == FieldSourcePreference.Entra
                    ? FieldMergeWinner.Entra
                    : FieldMergeWinner.Salto;

            case ConflictPolicy.ManualQueue:
                conflicts.Add(new SyncConflict
                {
                    RunId = runId,
                    EntraObjectId = entra.ObjectId,
                    SaltoKey = salto.SaltoKey,
                    FieldPath = map.FieldPath,
                    EntraValue = entraVal,
                    SaltoValue = saltoVal,
                });
                return FieldMergeWinner.Conflict;

            case ConflictPolicy.LastWriteWins:
            default:
                var entraTime = entra.LastModified ?? DateTimeOffset.MinValue;
                var saltoTime = salto.FieldRevisions.TryGetValue(map.FieldPath, out var rev)
                    ? rev.UpdatedAt
                    : DateTimeOffset.MinValue;
                if (entraTime > saltoTime)
                {
                    return FieldMergeWinner.Entra;
                }

                if (saltoTime > entraTime)
                {
                    return FieldMergeWinner.Salto;
                }

                return FieldMergeWinner.Entra;
        }
    }

    private static bool IsActive(FieldSyncDirection fieldDir, SyncDirection runDir, bool entraToSalto)
    {
        if (entraToSalto)
        {
            return (runDir & SyncDirection.EntraToSalto) != 0 &&
                   (fieldDir & FieldSyncDirection.EntraToSalto) != 0;
        }

        return (runDir & SyncDirection.SaltoToEntra) != 0 &&
               (fieldDir & FieldSyncDirection.SaltoToEntra) != 0;
    }
}