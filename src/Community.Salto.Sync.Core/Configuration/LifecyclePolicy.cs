using Community.Salto.Sync.Core.Model;

namespace Community.Salto.Sync.Core.Configuration;

/// <summary>
/// Lifecycle reactions — must be configured by the integrator (no SDK defaults).
/// </summary>
public sealed class LifecyclePolicy
{
    public LifecycleAction WhenEntraDisabled { get; set; } = LifecycleAction.NoOp;

    public LifecycleAction WhenEntraDeleted { get; set; } = LifecycleAction.NoOp;

    public LifecycleAction WhenSaltoBlocked { get; set; } = LifecycleAction.NoOp;
}