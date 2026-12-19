using Azure.Identity;
using Community.Salto.Sync.Core.Abstractions;
using Community.Salto.Sync.Core.Directory;
using Community.Salto.Sync.Core.Model;
using Community.Salto.Sync.Entra.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Users.Delta;

namespace Community.Salto.Sync.Entra;

public sealed class GraphEntraDirectory : IEntraDirectory
{
    private readonly GraphServiceClient _graph;
    private readonly EntraDirectoryOptions _options;

    public GraphEntraDirectory(IOptions<EntraDirectoryOptions> options)
    {
        _options = options.Value;
        _options.Validate();
        var credential = new ClientSecretCredential(_options.TenantId!, _options.ClientId!, _options.ClientSecret!);
        _graph = new GraphServiceClient(credential, scopes: ["https://graph.microsoft.com/.default"]);
    }

    public async Task<EntraUserSnapshot?> GetUserAsync(Guid objectId, CancellationToken ct)
    {
        try
        {
            var user = await _graph.Users[objectId.ToString()].GetAsync(request =>
            {
                request.QueryParameters.Select = _options.SelectFields;
            }, ct).ConfigureAwait(false);

            return user is null ? null : MapUser(user);
        }
        catch (Microsoft.Graph.Models.ODataErrors.ODataError ex) when (ex.ResponseStatusCode == 404)
        {
            return null;
        }
    }

    public async IAsyncEnumerable<EntraUserSnapshot> QueryUsersAsync(
        SyncUserFilter filter,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var request = _graph.Users.GetAsync(request =>
        {
            request.QueryParameters.Select = _options.SelectFields;
            request.QueryParameters.Top = 100;
            if (!string.IsNullOrWhiteSpace(filter.GraphODataFilter))
            {
                request.QueryParameters.Filter = filter.GraphODataFilter;
            }
        }, ct);

        var page = await request.ConfigureAwait(false);
        while (page?.Value is not null)
        {
            foreach (var user in page.Value)
            {
                if (user?.Id is null || !Guid.TryParse(user.Id, out var id))
                {
                    continue;
                }

                yield return MapUser(user);
            }

            if (string.IsNullOrEmpty(page.OdataNextLink))
            {
                yield break;
            }

            page = await _graph.Users.WithUrl(page.OdataNextLink).GetAsync(cancellationToken: ct).ConfigureAwait(false);
        }
    }

    public async Task<EntraDeltaPage> GetUserChangesAsync(string? deltaLink, CancellationToken ct)
    {
        DeltaGetResponse? response;
        if (string.IsNullOrEmpty(deltaLink))
        {
            response = await _graph.Users.Delta.GetAsDeltaGetResponseAsync(request =>
            {
                request.QueryParameters.Select = _options.SelectFields;
            }, ct).ConfigureAwait(false);
        }
        else
        {
            response = await _graph.Users.Delta.WithUrl(deltaLink).GetAsDeltaGetResponseAsync(cancellationToken: ct)
                .ConfigureAwait(false);
        }

        var changes = new List<EntraUserSnapshot>();
        if (response?.Value is not null)
        {
            foreach (var user in response.Value)
            {
                if (user?.Id is null || !Guid.TryParse(user.Id, out _))
                {
                    continue;
                }

                changes.Add(MapUser(user));
            }
        }

        return new EntraDeltaPage
        {
            Changes = changes,
            DeltaLink = response?.OdataDeltaLink,
            NextLink = response?.OdataNextLink,
        };
    }

    public async Task<Stream?> GetUserPhotoAsync(Guid objectId, CancellationToken ct)
    {
        try
        {
            var stream = await _graph.Users[objectId.ToString()].Photo.Content.GetAsync(cancellationToken: ct)
                .ConfigureAwait(false);
            return stream;
        }
        catch (Microsoft.Graph.Models.ODataErrors.ODataError ex) when (ex.ResponseStatusCode == 404)
        {
            return null;
        }
    }

    public async Task UpdateUserProfileAsync(Guid objectId, UserProfile profile, CancellationToken ct)
    {
        var patch = new User
        {
            GivenName = profile.GivenName,
            Surname = profile.FamilyName,
            DisplayName = profile.DisplayName,
            JobTitle = profile.Title,
            Mail = profile.Email,
            MobilePhone = profile.MobilePhone,
            BusinessPhones = string.IsNullOrWhiteSpace(profile.BusinessPhone)
                ? null
                : [profile.BusinessPhone],
        };

        await _graph.Users[objectId.ToString()].PatchAsync(patch, cancellationToken: ct).ConfigureAwait(false);
    }

    public Task SetAccountEnabledAsync(Guid objectId, bool enabled, CancellationToken ct) =>
        _graph.Users[objectId.ToString()].PatchAsync(new User { AccountEnabled = enabled }, cancellationToken: ct);

    public Task DeleteUserAsync(Guid objectId, CancellationToken ct) =>
        _graph.Users[objectId.ToString()].DeleteAsync(cancellationToken: ct);

    public async Task<Guid> ImportUserAsync(UserProfile profile, string userPrincipalName, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userPrincipalName);
        var user = new User
        {
            AccountEnabled = true,
            UserPrincipalName = userPrincipalName,
            MailNickname = userPrincipalName.Split('@')[0],
            GivenName = profile.GivenName,
            Surname = profile.FamilyName,
            DisplayName = profile.DisplayName ?? $"{profile.GivenName} {profile.FamilyName}".Trim(),
            JobTitle = profile.Title,
            Mail = profile.Email,
            MobilePhone = profile.MobilePhone,
            BusinessPhones = string.IsNullOrWhiteSpace(profile.BusinessPhone)
                ? null
                : [profile.BusinessPhone],
        };

        var created = await _graph.Users.PostAsync(user, cancellationToken: ct).ConfigureAwait(false);
        if (created?.Id is null || !Guid.TryParse(created.Id, out var objectId))
        {
            throw new InvalidOperationException("Entra user creation did not return an object id.");
        }

        return objectId;
    }

    public async Task<IReadOnlyList<Guid>> GetUserGroupIdsAsync(Guid objectId, CancellationToken ct)
    {
        var result = new List<Guid>();
        var groups = await _graph.Users[objectId.ToString()].MemberOf.GetAsync(cancellationToken: ct)
            .ConfigureAwait(false);

        if (groups?.Value is null)
        {
            return result;
        }

        foreach (var directoryObject in groups.Value)
        {
            if (directoryObject is Group g && g.Id is not null && Guid.TryParse(g.Id, out var groupId))
            {
                result.Add(groupId);
            }
        }

        return result;
    }

    private static EntraUserSnapshot MapUser(User user)
    {
        var id = Guid.Parse(user.Id!);
        var deleted = user.AdditionalData.ContainsKey("@removed");
        return new EntraUserSnapshot
        {
            ObjectId = id,
            AccountEnabled = user.AccountEnabled ?? true,
            Deleted = deleted,
            EmployeeId = user.EmployeeId,
            Etag = user.AdditionalData.TryGetValue("@odata.etag", out var etag) ? etag?.ToString() : null,
            LastModified = user.CreatedDateTime ?? DateTimeOffset.UtcNow,
            Profile = new UserProfile
            {
                GivenName = user.GivenName,
                FamilyName = user.Surname,
                DisplayName = user.DisplayName,
                Title = user.JobTitle,
                Email = user.Mail ?? user.UserPrincipalName,
                MobilePhone = user.MobilePhone,
                BusinessPhone = user.BusinessPhones?.FirstOrDefault(),
            },
        };
    }
}