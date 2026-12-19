using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Mapping;

internal static class ProfileFieldAccessor
{
    public static string? Get(UserProfile profile, string fieldPath) =>
        fieldPath switch
        {
            "Profile.GivenName" => profile.GivenName,
            "Profile.FamilyName" => profile.FamilyName,
            "Profile.DisplayName" => profile.DisplayName,
            "Profile.Title" => profile.Title,
            "Profile.Email" => profile.Email,
            "Profile.MobilePhone" => profile.MobilePhone,
            "Profile.BusinessPhone" => profile.BusinessPhone,
            _ => null,
        };

    public static void Set(UserProfile profile, string fieldPath, string? value)
    {
        switch (fieldPath)
        {
            case "Profile.GivenName": profile.GivenName = value; break;
            case "Profile.FamilyName": profile.FamilyName = value; break;
            case "Profile.DisplayName": profile.DisplayName = value; break;
            case "Profile.Title": profile.Title = value; break;
            case "Profile.Email": profile.Email = value; break;
            case "Profile.MobilePhone": profile.MobilePhone = value; break;
            case "Profile.BusinessPhone": profile.BusinessPhone = value; break;
        }
    }
}