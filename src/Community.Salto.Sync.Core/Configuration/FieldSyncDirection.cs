namespace Community.Salto.Sync.Core.Configuration;

[Flags]
public enum FieldSyncDirection
{
    None = 0,
    EntraToSalto = 1,
    SaltoToEntra = 2,
    Both = EntraToSalto | SaltoToEntra,
}