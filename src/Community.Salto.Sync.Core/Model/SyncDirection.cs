namespace Community.Salto.Sync.Core.Model;

[Flags]
public enum SyncDirection
{
    None = 0,
    EntraToSalto = 1,
    SaltoToEntra = 2,
    Bidirectional = EntraToSalto | SaltoToEntra,
}