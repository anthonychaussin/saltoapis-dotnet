using Community.Salto.Nebula.Configuration;
using Community.Salto.Nebula.Navigation;
using Saltoapis.Auth;
using Grpc.Core;
using Grpc.Net.Client;
using Saltoapis.Nebula.AccessRight.V1;
using Saltoapis.Nebula.File.V1;
using Saltoapis.Nebula.User.V1;

namespace Community.Salto.Nebula;

public sealed class SaltoNebulaClient : IAsyncDisposable, IDisposable
{
    private readonly GrpcChannel? _ownedChannel;
    private readonly bool _disposeChannel;
    private SaltoNebulaV1Api? _v1;

    private SaltoNebulaClient(GrpcChannel channel, SaltoNebulaClientOptions options, bool disposeChannel, IHttpClientFactory? httpClientFactory)
    {
        _ownedChannel = channel;
        _disposeChannel = disposeChannel;
        Options = options;

        var invoker = channel.CreateCallInvoker();
        var users = new UserService.UserServiceClient(invoker);
        var files = new FileService.FileServiceClient(invoker);
        var accessRights = new AccessRightService.AccessRightServiceClient(invoker);
        _v1 = new SaltoNebulaV1Api(users, files, accessRights, options.Parent!);
    }

    public SaltoNebulaClientOptions Options { get; }

    public SaltoNebulaV1Api V1 => _v1 ?? throw new ObjectDisposedException(nameof(SaltoNebulaClient));

    public static SaltoNebulaClient Create(SaltoNebulaClientOptions options, IHttpClientFactory? httpClientFactory = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        var credential = SaltoCredential
            .FromClientSecret(options.ClientId!, options.ClientSecret!)
            .CreateScoped(options.Scope);

        var callCredentials = SaltoapisCallCredentials.FromTokenProvider(credential);
        var channel = GrpcChannel.ForAddress(
            options.ApiHost,
            new GrpcChannelOptions
            {
                Credentials = ChannelCredentials.Create(new SslCredentials(), callCredentials),
            });

        return new SaltoNebulaClient(channel, options, disposeChannel: true, httpClientFactory);
    }

    public void Dispose()
    {
        _v1 = null;
        if (_disposeChannel)
        {
            _ownedChannel?.Dispose();
        }
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}