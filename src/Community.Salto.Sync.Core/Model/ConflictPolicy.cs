namespace Community.Salto.Sync.Core.Model;

public enum ConflictPolicy
{
    LastWriteWins = 0,
    SourceWinsPerField = 1,
    ManualQueue = 2,
}