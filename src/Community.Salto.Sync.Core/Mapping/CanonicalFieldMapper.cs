using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Directory;
using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Mapping;

internal static class CanonicalFieldMapper
{
    public static void ApplyEntraProfileToCanonical(
        CanonicalUser target,
        EntraUserSnapshot entra,
        IReadOnlyList<FieldMappingEntry> mappings,
        SyncDirection direction)
    {
        foreach (var map in mappings)
        {
            if (!IsEntraToSalto(map.Direction, direction))
            {
                continue;
            }

            switch (map.FieldPath)
            {
                case "Profile.GivenName":
                    target.Profile.GivenName = entra.Profile.GivenName;
                    break;
                case "Profile.FamilyName":
                    target.Profile.FamilyName = entra.Profile.FamilyName;
                    break;
                case "Profile.DisplayName":
                    target.Profile.DisplayName = entra.Profile.DisplayName;
                    break;
                case "Profile.Title":
                    target.Profile.Title = entra.Profile.Title;
                    break;
                case "Profile.Email":
                    target.Profile.Email = entra.Profile.Email;
                    break;
                case "Profile.MobilePhone":
                    target.Profile.MobilePhone = entra.Profile.MobilePhone;
                    break;
                case "Profile.BusinessPhone":
                    target.Profile.BusinessPhone = entra.Profile.BusinessPhone;
                    break;
            }
        }
    }

    public static void ApplyCanonicalProfileToEntra(
        EntraUserSnapshot target,
        CanonicalUser salto,
        IReadOnlyList<FieldMappingEntry> mappings,
        SyncDirection direction)
    {
        foreach (var map in mappings)
        {
            if (!IsSaltoToEntra(map.Direction, direction))
            {
                continue;
            }

            switch (map.FieldPath)
            {
                case "Profile.GivenName":
                    target.Profile.GivenName = salto.Profile.GivenName;
                    break;
                case "Profile.FamilyName":
                    target.Profile.FamilyName = salto.Profile.FamilyName;
                    break;
                case "Profile.DisplayName":
                    target.Profile.DisplayName = salto.Profile.DisplayName;
                    break;
                case "Profile.Title":
                    target.Profile.Title = salto.Profile.Title;
                    break;
                case "Profile.Email":
                    target.Profile.Email = salto.Profile.Email;
                    break;
                case "Profile.MobilePhone":
                    target.Profile.MobilePhone = salto.Profile.MobilePhone;
                    break;
                case "Profile.BusinessPhone":
                    target.Profile.BusinessPhone = salto.Profile.BusinessPhone;
                    break;
            }
        }
    }

    private static bool IsEntraToSalto(FieldSyncDirection fieldDir, SyncDirection runDir) =>
        (runDir & SyncDirection.EntraToSalto) != 0 &&
        (fieldDir & FieldSyncDirection.EntraToSalto) != 0;

    private static bool IsSaltoToEntra(FieldSyncDirection fieldDir, SyncDirection runDir) =>
        (runDir & SyncDirection.SaltoToEntra) != 0 &&
        (fieldDir & FieldSyncDirection.SaltoToEntra) != 0;
}