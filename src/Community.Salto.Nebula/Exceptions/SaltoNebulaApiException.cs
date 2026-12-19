using Grpc.Core;

namespace Community.Salto.Nebula.Exceptions;

public sealed class SaltoNebulaApiException : Exception
{
    public SaltoNebulaApiException(StatusCode statusCode, string message, Exception? inner = null)
        : base(message, inner)
    {
        StatusCode = statusCode;
    }

    public StatusCode StatusCode { get; }

    public static SaltoNebulaApiException FromRpc(RpcException ex) =>
        new(ex.StatusCode, ex.Status.Detail, ex);
}