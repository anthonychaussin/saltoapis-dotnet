namespace Community.Saltoapis.Space.Resources;

/// <summary>Paging parameters for <c>/api/v1/Encoders</c> (uses <c>maxRows</c>).</summary>
public sealed class SaltoSpaceEncoderListRequest
{
    public int? MaxRows { get; init; }
}