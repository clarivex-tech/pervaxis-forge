namespace Pervaxis.Forge.Engine.Manifest;

/// <summary>
/// The feature catalog a print offers: the modules and the features inside them.
/// Generated into the print's entitlement catalog at startup. Platform admins switch modules per tenant,
/// and tenant admins grant features per role.
/// </summary>
public sealed record EntitlementsConfig
{
    /// <summary>Modules the print offers, for example <c>loans</c>.</summary>
    public IReadOnlyList<EntitlementModuleConfig> Modules { get; init; } = [];

    /// <summary>Features inside those modules, for example <c>loans.leads.view</c>.</summary>
    public IReadOnlyList<EntitlementFeatureConfig> Features { get; init; } = [];
}

/// <summary>A module in the entitlement catalog.</summary>
/// <param name="Key">Stable module key. Lowercase letters, digits and hyphens.</param>
/// <param name="DisplayName">Name shown in the admin screen.</param>
public sealed record EntitlementModuleConfig(string Key, string DisplayName);

/// <summary>A feature in the entitlement catalog.</summary>
/// <param name="Key">Stable feature key, such as <c>loans.leads.view</c>. Lowercase letters, digits, dots and hyphens.</param>
/// <param name="ModuleKey">The module this feature belongs to. Must be declared in <c>Modules</c>.</param>
/// <param name="DisplayName">Name shown in the admin screen.</param>
public sealed record EntitlementFeatureConfig(string Key, string ModuleKey, string DisplayName);
