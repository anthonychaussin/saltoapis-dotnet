using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Community.Saltoapis.Space.DependencyInjection;
using Community.Saltoapis.Space.Exceptions;
using Community.Saltoapis.Space.Generated.Models;
using Community.Saltoapis.Space.Resources;

namespace Community.Saltoapis.Space.Tests;

public class SaltoSpaceNavigationTests
{
    [Fact]
    public void V1_And_Space_Expose_Resource_Helpers()
    {
        using var client = SaltoSpaceClient.CreateWithAccessToken("token-for-test");

        Assert.NotNull(client.V1);
        Assert.Same(client.V1, client.Space);
        Assert.NotNull(client.V1.Doors);
        Assert.NotNull(client.V1.Users);
        Assert.NotNull(client.V1.Keys);
    }

    [Fact]
    public async Task DisposeAsync_Completes()
    {
        var client = SaltoSpaceClient.CreateWithAccessToken("token");
        await client.DisposeAsync();
    }
}

public class SaltoSpaceExceptionMappingTests
{
    [Fact]
    public void FromProblemDetails_Uses_Detail_And_Status()
    {
        var problem = new ProblemDetails
        {
            Status = 403,
            Title = "Forbidden",
            Detail = "Not allowed to open door.",
            Type = "https://salto.example/errors/forbidden",
        };

        var ex = SaltoSpaceExceptionMapping.FromProblemDetails(problem);

        Assert.Equal(403, ex.StatusCode);
        Assert.Equal("Not allowed to open door.", ex.Message);
        Assert.Equal(problem.Type, ex.ErrorCode);
    }

    [Fact]
    public void TryMap_Returns_True_For_ProblemDetails()
    {
        var problem = new ProblemDetails { Status = 401, Title = "Unauthorized" };

        var mapped = SaltoSpaceExceptionMapping.TryMap(problem, out var apiEx);

        Assert.True(mapped);
        Assert.Equal(401, apiEx.StatusCode);
    }
}

public class DoorsResourceIntegrationTests
{
    [Fact]
    public async Task ListPageAsync_Parses_Filtered_Response()
    {
        var handler = new StubHandler(request =>
        {
            Assert.Contains("/api/v1/Doors/Filtered", request.RequestUri!.AbsoluteUri, StringComparison.Ordinal);
            Assert.Contains("maxCount=2", request.RequestUri.Query, StringComparison.Ordinal);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {
                      "success": true,
                      "data": [
                        { "extDoorId": "D1" },
                        { "extDoorId": "D2" }
                      ]
                    }
                    """,
                    Encoding.UTF8,
                    "application/json"),
            };
        });

        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://space.api.saltoidm.app/") };
        using var client = SaltoSpaceClient.CreateWithAccessToken("test-token", httpClient: http);

        var response = await client.V1.Doors.ListPageAsync(new SaltoSpacePageRequest { MaxCount = 2 });

        Assert.True(response.Success);
        Assert.Equal(2, response.Items.Count);
        Assert.Equal("D1", response.Items[0].ExtDoorId);
    }

    [Fact]
    public async Task EnumerateAsync_Follows_Cursor_Pages()
    {
        var call = 0;
        var handler = new StubHandler(request =>
        {
            call++;
            if (call == 1)
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """{"success":true,"data":[{"extDoorId":"D1"},{"extDoorId":"D2"}]}""",
                        Encoding.UTF8,
                        "application/json"),
                };
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"success":true,"data":[{"extDoorId":"D3"}]}""",
                    Encoding.UTF8,
                    "application/json"),
            };
        });

        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://space.api.saltoidm.app/") };
        using var client = SaltoSpaceClient.CreateWithAccessToken("test-token", httpClient: http);

        var ids = new List<string>();
        await foreach (var door in client.V1.Doors.EnumerateAsync(
                           new SaltoSpacePageRequest { MaxCount = 2 }))
        {
            ids.Add(door.ExtDoorId!);
        }

        Assert.Equal(["D1", "D2", "D3"], ids);
        Assert.Equal(2, call);
    }
}

public class KeysResourceIntegrationTests
{
    [Fact]
    public async Task AssignNewKeyAsync_Sends_Encoder_And_User_In_Body()
    {
        string? body = null;
        var handler = new StubHandler(request =>
        {
            Assert.Equal("/api/v1/Keys/AssignNewKey", request.RequestUri!.AbsolutePath);
            body = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"success":true,"data":{"romCode":"ROM1"}}""",
                    Encoding.UTF8,
                    "application/json"),
            };
        });

        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://space.api.saltoidm.app/") };
        using var client = SaltoSpaceClient.CreateWithAccessToken("test-token", httpClient: http);

        var result = await client.V1.Keys.AssignNewKeyAsync(
            extUserId: "U1",
            encoderId: "ENC-9",
            returnRomCode: true,
            timeoutSeconds: 30);

        Assert.NotNull(body);
        Assert.Contains("U1", body, StringComparison.Ordinal);
        Assert.Contains("ENC-9", body, StringComparison.Ordinal);
        Assert.True(result.Success);
    }
}

public class SaltoSpaceDiConfigurationTests
{
    [Fact]
    public void AddSaltoSpace_Binds_IConfiguration_Section()
    {
        var settings = new Dictionary<string, string?>
        {
            ["SaltoSpace:AccessToken"] = "cfg-token",
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection();
        services.AddSaltoSpace(configuration);

        using var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<SaltoSpaceClient>();
        Assert.NotNull(client.Api);
    }
}
