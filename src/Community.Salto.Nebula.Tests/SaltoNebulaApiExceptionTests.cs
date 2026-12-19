using Community.Salto.Nebula.Exceptions;
using Grpc.Core;

namespace Community.Salto.Nebula.Tests;

public sealed class SaltoNebulaApiExceptionTests
{
    [Fact]
    public void FromRpc_maps_status_and_detail()
    {
        var rpc = new RpcException(new Status(StatusCode.NotFound, "user missing"));
        var ex = SaltoNebulaApiException.FromRpc(rpc);

        Assert.Equal(StatusCode.NotFound, ex.StatusCode);
        Assert.Equal("user missing", ex.Message);
        Assert.Same(rpc, ex.InnerException);
    }
}