namespace Community.Salto.Sync.Core.Model;

public sealed class UserProfile
{
    public string? GivenName { get; set; }

    public string? FamilyName { get; set; }

    public string? DisplayName { get; set; }

    public string? Title { get; set; }

    public string? Email { get; set; }

    public string? MobilePhone { get; set; }

    public string? BusinessPhone { get; set; }
}