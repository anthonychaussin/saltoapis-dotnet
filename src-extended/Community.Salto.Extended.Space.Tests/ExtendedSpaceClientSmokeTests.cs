using Community.Salto.Extended.Space.AccessLevels.V1.Generated;
using Community.Salto.Extended.Space.Doors.V1.Generated;
using Community.Salto.Extended.Space.Encoders.V1.Generated;
using Community.Salto.Extended.Space.Keys.V1.Generated;
using Community.Salto.Extended.Space.MobileKeys.V1.Generated;
using Community.Salto.Extended.Space.Users.V1.Generated;
using Community.Salto.Extended.Space.Zones.V1.Generated;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;

namespace Community.Salto.Extended.Space.Tests;

public sealed class ExtendedSpaceClientSmokeTests
{
    private static HttpClientRequestAdapter CreateAdapter() =>
        new(new AnonymousAuthenticationProvider(), httpClient: new HttpClient())
        {
            BaseUrl = "https://space.api.saltoidm.app/",
        };

    [Theory]
    [InlineData(typeof(SaltoSpaceAccessLevelsApiClient))]
    [InlineData(typeof(SaltoSpaceDoorsApiClient))]
    [InlineData(typeof(SaltoSpaceEncodersApiClient))]
    [InlineData(typeof(SaltoSpaceKeysApiClient))]
    [InlineData(typeof(SaltoSpaceMobileKeysApiClient))]
    [InlineData(typeof(SaltoSpaceUsersApiClient))]
    [InlineData(typeof(SaltoSpaceZonesApiClient))]
    public void Domain_clients_construct_with_kiota_adapter(Type clientType)
    {
        var adapter = CreateAdapter();
        var client = Activator.CreateInstance(clientType, adapter);
        Assert.NotNull(client);
    }

    [Fact]
    public void Doors_client_exposes_v1_doors_request_builder()
    {
        var client = new SaltoSpaceDoorsApiClient(CreateAdapter());
        Assert.NotNull(client.Api.V1.Doors);
    }
}