using Community.Salto.Sync.Core.Configuration;
using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Builder;

public sealed class UserMappingBuilder
{
    private readonly EntraSaltoSyncOptions _options;
    private readonly List<FieldMappingEntry> _fields = new();
    private FieldSyncDirection _defaultDirection = FieldSyncDirection.EntraToSalto;

    internal UserMappingBuilder(EntraSaltoSyncOptions options) => _options = options;

    public UserMappingBuilder FromEntraToSalto()
    {
        _defaultDirection = FieldSyncDirection.EntraToSalto;
        return this;
    }

    public UserMappingBuilder FromSaltoToEntra()
    {
        _defaultDirection = FieldSyncDirection.SaltoToEntra;
        return this;
    }

    public UserMappingBuilder BidirectionalFields()
    {
        _defaultDirection = FieldSyncDirection.Both;
        return this;
    }

    public UserMappingBuilder CorrelateByEntraObjectId(bool asSaltoExtUserId = true)
    {
        _options.CorrelateByEntraObjectIdAsSaltoKey = asSaltoExtUserId;
        return this;
    }

    public UserMappingBuilder IncludeEntraGroups(params Guid[] groupIds)
    {
        _options.IncludeEntraGroupIds = groupIds.ToHashSet();
        return this;
    }

    public UserMappingBuilder SyncAccess(bool enabled = true)
    {
        _options.SyncAccess = enabled;
        return this;
    }

    public UserMappingBuilder SyncPhotos(bool enabled = true)
    {
        _options.SyncPhotos = enabled;
        return this;
    }

    public UserMappingBuilder Lifecycle(Action<LifecyclePolicyBuilder> configure)
    {
        var b = new LifecyclePolicyBuilder(_options.Lifecycle);
        configure(b);
        return this;
    }

    public UserMappingBuilder Field(
        string fieldPath,
        Action<FieldMappingBuilder>? configure = null)
    {
        var entry = new FieldMappingEntry { FieldPath = fieldPath, Direction = _defaultDirection };
        var builder = new FieldMappingBuilder(entry);
        configure?.Invoke(builder);
        _fields.Add(entry);
        return this;
    }

    internal void Apply()
    {
        if (_fields.Count > 0)
        {
            _options.FieldMappings = _fields;
        }
    }
}

public sealed class FieldMappingBuilder
{
    private readonly FieldMappingEntry _entry;

    internal FieldMappingBuilder(FieldMappingEntry entry) => _entry = entry;

    public FieldMappingBuilder EntraToSalto()
    {
        _entry.Direction = FieldSyncDirection.EntraToSalto;
        return this;
    }

    public FieldMappingBuilder SaltoToEntra()
    {
        _entry.Direction = FieldSyncDirection.SaltoToEntra;
        return this;
    }

    public FieldMappingBuilder BothWays()
    {
        _entry.Direction = FieldSyncDirection.Both;
        return this;
    }

    public FieldMappingBuilder OnConflictPrefer(FieldSourcePreference source)
    {
        _entry.ConflictSourcePreference = source;
        return this;
    }
}

public sealed class LifecyclePolicyBuilder
{
    private readonly LifecyclePolicy _policy;

    internal LifecyclePolicyBuilder(LifecyclePolicy policy) => _policy = policy;

    public LifecyclePolicyBuilder WhenEntraDisabled(LifecycleAction action)
    {
        _policy.WhenEntraDisabled = action;
        return this;
    }

    public LifecyclePolicyBuilder WhenEntraDeleted(LifecycleAction action)
    {
        _policy.WhenEntraDeleted = action;
        return this;
    }

    public LifecyclePolicyBuilder WhenSaltoBlocked(LifecycleAction action)
    {
        _policy.WhenSaltoBlocked = action;
        return this;
    }
}