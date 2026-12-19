namespace Community.Salto.Sync.Core.Engine;

/// <summary>Mutation categories deduplicated per sync run (RunId + EntraObjectId + action).</summary>
public enum SyncMutationAction
{
    SaltoUpsert,
    EntraProfilePatch,
    LifecycleSalto,
    LifecycleEntra,
    AccessApply,
    PhotoSync,
    OrphanImport,
}