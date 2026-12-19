using Community.Salto.Nebula.Exceptions;
using Grpc.Core;
using Saltoapis.Nebula.File.V1;

namespace Community.Salto.Nebula.Resources;

public sealed class FilesResource
{
    private readonly FileService.FileServiceClient _files;
    private readonly string _parent;
    private readonly IHttpClientFactory? _httpClientFactory;

    internal FilesResource(
        FileService.FileServiceClient files,
        string parent,
        IHttpClientFactory? httpClientFactory = null)
    {
        _files = files;
        _parent = parent;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// Creates a file resource and uploads binary content to the signed upload URI.
    /// Returns the file resource name for assignment to <c>User.photo</c>.
    /// </summary>
    public async Task<string> UploadAsync(
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);

        Saltoapis.Nebula.File.V1.File created;
        try
        {
            created = await _files
                .CreateFileAsync(new CreateFileRequest { Parent = _parent }, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (RpcException ex)
        {
            throw SaltoNebulaApiException.FromRpc(ex);
        }

        if (string.IsNullOrWhiteSpace(created.UploadUri))
        {
            throw new InvalidOperationException("CreateFile response did not include uploadUri.");
        }

        using var http = _httpClientFactory?.CreateClient() ?? new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Put, created.UploadUri);
        request.Content = new StreamContent(content);
        request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);

        using var response = await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        return created.Name;
    }
}