using Community.Salto.Nebula;
using Community.Salto.Sync.Core.Abstractions;
using Community.Salto.Sync.Core.Directory;
using Community.Salto.Sync.Core.Model;
using Microsoft.Extensions.DependencyInjection;
using NebulaUser = Saltoapis.Nebula.User.V1.User;
using Saltoapis.Nebula.User.V1;

namespace Community.Salto.Sync.Nebula;

public sealed class NebulaSaltoDirectory : ISaltoDirectory
{
    private readonly SaltoNebulaClient _client;
    private readonly string _parent;

    public NebulaSaltoDirectory(SaltoNebulaClient client)
    {
        _client = client;
        _parent = client.Options.Parent!;
    }

    public SaltoProduct Product => SaltoProduct.Nebula;

    public async IAsyncEnumerable<CanonicalUser> ListUsersAsync(
        SyncUserFilter filter,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        await foreach (var user in _client.V1.Users.EnumerateAsync(cancellationToken: ct).ConfigureAwait(false))
        {
            yield return MapFromNebula(user);
        }
    }

    public async Task<CanonicalUser?> GetUserAsync(string saltoKey, CancellationToken ct)
    {
        var name = saltoKey.Contains('/') ? saltoKey : $"{_parent}/users/{saltoKey}";
        var user = await _client.V1.Users.GetAsync(name, ct).ConfigureAwait(false);
        return MapFromNebula(user);
    }

    public async Task<SaltoWriteResult> UpsertUserAsync(
        CanonicalUser desired,
        SaltoUpsertOptions options,
        CancellationToken ct)
    {
        var proto = MapToNebula(desired);
        if (options.IsCreate)
        {
            var created = await _client.V1.Users.CreateAsync(proto, desired.SaltoKey, ct).ConfigureAwait(false);
            return new SaltoWriteResult { SaltoKey = created.Name, Created = true };
        }

        var name = desired.SaltoKey!.Contains('/') ? desired.SaltoKey : $"{_parent}/users/{desired.SaltoKey}";
        proto.Name = name;
        var updated = await _client.V1.Users.UpdateAsync(
            proto,
            ["given_name", "family_name", "display_name", "email"],
            ct).ConfigureAwait(false);
        return new SaltoWriteResult { SaltoKey = updated.Name, Updated = true };
    }

    public async Task ApplyAccessAsync(string saltoKey, IReadOnlyList<AccessGrant> grants, CancellationToken ct)
    {
        var userName = saltoKey.Contains('/') ? saltoKey : $"{_parent}/users/{saltoKey}";
        var existing = new List<UserAccessRight>();
        await foreach (var right in _client.V1.UserAccessRights.EnumerateAsync(userName, cancellationToken: ct)
                           .ConfigureAwait(false))
        {
            existing.Add(right);
        }

        var desired = grants.Select(g => g.GrantId).ToHashSet(StringComparer.Ordinal);
        foreach (var old in existing)
        {
            if (!desired.Contains(old.AccessRight))
            {
                await _client.V1.UserAccessRights.DeleteAsync(old.Name, ct).ConfigureAwait(false);
            }
        }

        var have = existing.Select(e => e.AccessRight).ToHashSet(StringComparer.Ordinal);
        foreach (var grant in grants)
        {
            if (have.Contains(grant.GrantId))
            {
                continue;
            }

            await _client.V1.UserAccessRights.CreateAsync(userName, new UserAccessRight
            {
                AccessRight = grant.GrantId,
            }, ct).ConfigureAwait(false);
        }
    }

    public async Task SetUserBlockedAsync(string saltoKey, bool blocked, CancellationToken ct)
    {
        var name = saltoKey.Contains('/') ? saltoKey : $"{_parent}/users/{saltoKey}";
        if (blocked)
        {
            await _client.V1.Users.BlockAsync(name, ct).ConfigureAwait(false);
        }
        else
        {
            await _client.V1.Users.UnblockAsync(name, ct).ConfigureAwait(false);
        }
    }

    public Task DeleteUserAsync(string saltoKey, CancellationToken ct)
    {
        var name = saltoKey.Contains('/') ? saltoKey : $"{_parent}/users/{saltoKey}";
        return _client.V1.Users.DeleteAsync(name, ct);
    }

    public async Task ClearPhotoAsync(string saltoKey, CancellationToken ct)
    {
        var name = saltoKey.Contains('/') ? saltoKey : $"{_parent}/users/{saltoKey}";
        var user = new NebulaUser { Name = name, Photo = string.Empty };
        await _client.V1.Users.UpdateAsync(user, ["photo"], ct).ConfigureAwait(false);
    }

    public async Task UploadPhotoAsync(string saltoKey, PhotoPayload photo, CancellationToken ct)
    {
        var fileName = await _client.V1.Files.UploadAsync(photo.Content, photo.ContentType, ct).ConfigureAwait(false);
        var name = saltoKey.Contains('/') ? saltoKey : $"{_parent}/users/{saltoKey}";
        var user = new NebulaUser { Name = name, Photo = fileName };
        await _client.V1.Users.UpdateAsync(user, ["photo"], ct).ConfigureAwait(false);
    }

    private static CanonicalUser MapFromNebula(NebulaUser user) =>
        new()
        {
            SaltoKey = user.Name,
            Profile = new UserProfile
            {
                GivenName = user.GivenName,
                FamilyName = user.FamilyName,
                DisplayName = user.DisplayName,
                Email = user.Email,
            },
            Lifecycle = user.Blocked ? LifecycleState.Blocked : LifecycleState.Active,
        };

    private static NebulaUser MapToNebula(CanonicalUser user) =>
        new()
        {
            Parent = user.SaltoKey?.Contains('/') == true
                ? string.Join('/', user.SaltoKey.Split('/')[..^2])
                : string.Empty,
            GivenName = user.Profile.GivenName ?? string.Empty,
            FamilyName = user.Profile.FamilyName ?? string.Empty,
            DisplayName = user.Profile.DisplayName ?? string.Empty,
            Email = user.Profile.Email ?? string.Empty,
        };
}

public static class NebulaSaltoDirectoryServiceCollectionExtensions
{
    public static IServiceCollection AddNebulaSaltoDirectory(this IServiceCollection services)
    {
        services.AddSingleton<ISaltoDirectory, NebulaSaltoDirectory>();
        return services;
    }
}