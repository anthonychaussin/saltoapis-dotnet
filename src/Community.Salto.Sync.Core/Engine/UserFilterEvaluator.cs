using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Directory;

namespace Community.Salto.Sync.Core.Engine;

internal static class UserFilterEvaluator
{
    public static async Task<bool> IsEntraUserInScopeAsync(
        EntraSaltoSyncOptions options,
        IReadOnlyList<Guid> userGroupIds,
        CancellationToken ct)
    {
        if (options.IncludeEntraGroupIds is { Count: > 0 } include)
        {
            if (!userGroupIds.Any(include.Contains))
            {
                return false;
            }
        }

        await Task.CompletedTask;
        return true;
    }

    public static SyncUserFilter ToFilter(EntraSaltoSyncOptions options) =>
        new()
        {
            IncludeEntraGroupIds = options.IncludeEntraGroupIds,
            GraphODataFilter = null,
        };
}