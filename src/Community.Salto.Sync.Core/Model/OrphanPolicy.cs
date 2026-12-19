namespace Community.Salto.Sync.Core.Model;

public enum OrphanPolicy
{
    Ignore = 0,
    DisableInSalto = 1,
    ImportToEntra = 2,
    ReportOnly = 3,
}