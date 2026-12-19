using Community.Saltoapis.Space.Resources;
using V1RequestBuilder = Community.Saltoapis.Space.Generated.Api.V1.V1RequestBuilder;

namespace Community.Saltoapis.Space.Navigation;

/// <summary>
/// Ergonomic entry point for Salto Space API v1 (<c>/api/v1</c>), without navigating <c>Api.Api.V1</c>.
/// </summary>
public sealed class SaltoSpaceV1Api
{
    private readonly V1RequestBuilder _v1;

    /// <summary>Creates a v1 navigation facade over the Kiota request builder.</summary>
    public SaltoSpaceV1Api(V1RequestBuilder v1)
    {
        _v1 = v1 ?? throw new ArgumentNullException(nameof(v1));
    }

    /// <summary>Doors, online open, and related operations.</summary>
    public DoorsResource Doors => new(_v1.Doors);

    /// <summary>Users and paging.</summary>
    public UsersResource Users => new(_v1.Users);

    /// <summary>Zones.</summary>
    public ZonesResource Zones => new(_v1.Zones);

    /// <summary>Access levels (external group IDs).</summary>
    public AccessLevelsResource AccessLevels => new(_v1.AccessLevels);

    /// <summary>Physical keys at encoders.</summary>
    public KeysResource Keys => new(_v1.Keys);

    /// <summary>JustIN mobile keys.</summary>
    public MobileKeysResource MobileKeys => new(_v1.MobileKeys);

    /// <summary>Encoders.</summary>
    public EncodersResource Encoders => new(_v1.Encoders);
}