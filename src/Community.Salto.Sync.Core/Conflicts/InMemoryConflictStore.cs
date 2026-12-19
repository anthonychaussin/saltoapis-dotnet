namespace Community.Salto.Sync.Core.Conflicts;

public sealed class InMemoryConflictStore : IConflictStore
{
    private readonly List<SyncConflict> _conflicts = new();

    public Task RecordAsync(SyncConflict conflict, CancellationToken ct)
    {
        _conflicts.Add(conflict);
        return Task.CompletedTask;
    }

    public async IAsyncEnumerable<SyncConflict> ListAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        foreach (var c in _conflicts)
        {
            ct.ThrowIfCancellationRequested();
            yield return c;
        }

        await Task.CompletedTask;
    }
}