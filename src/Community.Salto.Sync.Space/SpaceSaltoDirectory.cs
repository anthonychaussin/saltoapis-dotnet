using Community.Salto.Sync.Core.Abstractions;
using Community.Salto.Sync.Core.Directory;
using Community.Salto.Sync.Core.Model;
using Community.Saltoapis.Space;
using Community.Saltoapis.Space.Generated.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Community.Salto.Sync.Space;

public sealed class SpaceSaltoDirectory : ISaltoDirectory
{
    private readonly SaltoSpaceClient _client;

    public SpaceSaltoDirectory(SaltoSpaceClient client) => _client = client;

    public SaltoProduct Product => SaltoProduct.Space;

    public async IAsyncEnumerable<CanonicalUser> ListUsersAsync(
        SyncUserFilter filter,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        await foreach (var user in _client.V1.Users.EnumerateAsync(cancellationToken: ct).ConfigureAwait(false))
        {
            yield return MapFromSpace(user);
        }
    }

    public async Task<CanonicalUser?> GetUserAsync(string saltoKey, CancellationToken ct)
    {
        var result = await _client.V1.Users.GetAsync(saltoKey, ct).ConfigureAwait(false);
        return result.Value is null ? null : MapFromSpace(result.Value);
    }

    public async Task<SaltoWriteResult> UpsertUserAsync(
        CanonicalUser desired,
        SaltoUpsertOptions options,
        CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(desired.SaltoKey);
        var saltoUser = options.IsCreate
            ? new SaltoUser { ExtUserId = desired.SaltoKey }
            : (await _client.V1.Users.GetAsync(desired.SaltoKey!, ct).ConfigureAwait(false)).Value
              ?? new SaltoUser { ExtUserId = desired.SaltoKey };

        MergeProfile(desired, saltoUser);

        if (options.IsCreate)
        {
            await _client.V1.Users.CreateAsync(saltoUser, ct).ConfigureAwait(false);
            return new SaltoWriteResult { SaltoKey = desired.SaltoKey!, Created = true };
        }

        await _client.V1.Users.UpdateAsync(desired.SaltoKey!, saltoUser, ct).ConfigureAwait(false);
        return new SaltoWriteResult { SaltoKey = desired.SaltoKey!, Updated = true };
    }

    public async Task ApplyAccessAsync(string saltoKey, IReadOnlyList<AccessGrant> grants, CancellationToken ct)
    {
        var existing = await _client.V1.Users.GetAsync(saltoKey, ct).ConfigureAwait(false);
        if (existing.Value is null)
        {
            return;
        }

        var user = existing.Value;
        user.GroupMembership = grants.Select(g => new UserGroup { ExtGroupID = g.GrantId }).ToList();
        await _client.V1.Users.UpdateAsync(saltoKey, user, ct).ConfigureAwait(false);
    }

    public async Task SetUserBlockedAsync(string saltoKey, bool blocked, CancellationToken ct)
    {
        var existing = await _client.V1.Users.GetAsync(saltoKey, ct).ConfigureAwait(false);
        if (existing.Value is null)
        {
            return;
        }

        var user = existing.Value;
        user.IsBanned = blocked;
        await _client.V1.Users.UpdateAsync(saltoKey, user, ct).ConfigureAwait(false);
    }

    public async Task DeleteUserAsync(string saltoKey, CancellationToken ct) =>
        await _client.V1.Users.DeleteAsync(saltoKey, ct).ConfigureAwait(false);

    public Task UploadPhotoAsync(string saltoKey, PhotoPayload photo, CancellationToken ct) =>
        throw new NotSupportedException("Salto Space photo sync is out of scope for this SDK.");

    public Task ClearPhotoAsync(string saltoKey, CancellationToken ct) =>
        throw new NotSupportedException("Salto Space photo sync is out of scope for this SDK.");

    private static void MergeProfile(CanonicalUser desired, SaltoUser target)
    {
        target.FirstName = desired.Profile.GivenName;
        target.LastName = desired.Profile.FamilyName;
        target.Title = desired.Profile.Title;
        target.PhoneNumber = desired.Profile.MobilePhone ?? desired.Profile.BusinessPhone;
        target.ExtUserId ??= desired.SaltoKey;
    }

    private static CanonicalUser MapFromSpace(SaltoUser user)
    {
        return new CanonicalUser
        {
            SaltoKey = user.ExtUserId,
            Profile = new UserProfile
            {
                GivenName = user.FirstName,
                FamilyName = user.LastName,
                Title = user.Title,
                MobilePhone = user.PhoneNumber,
            },
            Lifecycle = user.IsBanned == true ? LifecycleState.Blocked : LifecycleState.Active,
        };
    }
}

public static class SpaceSaltoDirectoryServiceCollectionExtensions
{
    public static IServiceCollection AddSpaceSaltoDirectory(this IServiceCollection services)
    {
        services.AddSingleton<ISaltoDirectory, SpaceSaltoDirectory>();
        return services;
    }
}