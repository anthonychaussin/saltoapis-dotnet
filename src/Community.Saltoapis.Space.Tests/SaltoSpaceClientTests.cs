using System.Net;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Community.Saltoapis.Space.Auth;
using Community.Saltoapis.Space.Configuration;
using Community.Saltoapis.Space.DependencyInjection;
using Community.Saltoapis.Space.Exceptions;

namespace Community.Saltoapis.Space.Tests;

public class SaltoSpaceDefaultsTests
{
    [Fact]
    public void ApiBaseUrl_Matches_OpenApi_Server()
    {
        Assert.Equal("https://space.api.saltoidm.app/", SaltoSpaceDefaults.ApiBaseUrl);
    }
}

public class SaltoSpaceTokenServiceTests
{
    [Fact]
    public async Task GetAccessTokenAsync_Uses_ClientCredentials()
    {
        var handler = new StubHandler(request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(SaltoSpaceDefaults.TokenEndpoint, request.RequestUri?.AbsoluteUri);
            var body = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            Assert.Contains("grant_type=client_credentials", body, StringComparison.Ordinal);
            Assert.Contains("client_id=test-id", body, StringComparison.Ordinal);
            Assert.Contains("client_secret=test-secret", body, StringComparison.Ordinal);
            Assert.Contains("scope=Bluefield.Apis.SaltoSpace.Api", body, StringComparison.Ordinal);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"access_token":"abc","token_type":"Bearer","expires_in":3600}""",
                    Encoding.UTF8,
                    "application/json"),
            };
        });

        using var http = new HttpClient(handler);
        var options = new SaltoSpaceClientOptions
        {
            ClientId = "test-id",
            ClientSecret = "test-secret",
        };
        var service = new SaltoSpaceTokenService(http, options);

        var token = await service.GetAccessTokenAsync();

        Assert.Equal("abc", token);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task GetAccessTokenAsync_Caches_Until_Expiry()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """{"access_token":"cached","token_type":"Bearer","expires_in":3600}""",
                Encoding.UTF8,
                "application/json"),
        });

        using var http = new HttpClient(handler);
        var options = new SaltoSpaceClientOptions
        {
            ClientId = "id",
            ClientSecret = "secret",
        };
        var service = new SaltoSpaceTokenService(http, options);

        var first = await service.GetAccessTokenAsync();
        var second = await service.GetAccessTokenAsync();

        Assert.Equal(first, second);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task GetAccessTokenAsync_Throws_SaltoSpaceApiException_On_Failure()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent("invalid_client"),
        });

        using var http = new HttpClient(handler);
        var options = new SaltoSpaceClientOptions
        {
            ClientId = "id",
            ClientSecret = "wrong",
        };
        var service = new SaltoSpaceTokenService(http, options);

        var ex = await Assert.ThrowsAsync<SaltoSpaceApiException>(() => service.GetAccessTokenAsync());
        Assert.Equal(401, ex.StatusCode);
    }
}

public class SaltoSpaceClientRegistrationTests
{
    [Fact]
    public void AddSaltoSpace_Registers_Client()
    {
        var services = new ServiceCollection();
        services.AddSaltoSpace(o =>
        {
            o.AccessToken = "static-token";
        });

        using var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<SaltoSpaceClient>();
        Assert.NotNull(client.Api);
    }
}

internal sealed class StubHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;

    public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) => _handler = handler;

    public int CallCount { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        CallCount++;
        return Task.FromResult(_handler(request));
    }
}