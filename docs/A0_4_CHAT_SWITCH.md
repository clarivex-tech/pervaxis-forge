# A0.4 Chat on/off switch: Entitlements or FeatureFlags

**Question:** Should the chat on/off switch use FeatureFlags or Entitlements?

**Decision:** Use **Entitlements** for the per-tenant commercial switch. Keep `Chat:Enabled` as a global operational kill switch. Do not use `ITenantFeatureFlags` for this.

## Proof

**Entitlements**

- `Genesis\src\Pervaxis.Genesis.Entitlements\EntitlementService.cs`, `IEntitlementService`:
  - `IsEnabledAsync(tenantId, roles, featureKey)` returns true only when the module is enabled for the tenant and one of the user's roles is granted the feature.
  - `SetModuleEnabledAsync` is for platform admins; `SetRoleFeatureAsync` is for tenant admins.
- Every query is filtered by `TenantId`. Changes are stored in the database and apply on the next check, so no restart is needed.
- Forge registers it when the Entitlements module is selected (`ForgeHost.cstemplate.sbn`, around lines 109–120).

**FeatureFlags**

- `Core\src\Pervaxis.Core.Abstractions\MultiTenancy\ITenantFeatureFlags.cs` defines the interface.
- No implementation of `ITenantFeatureFlags` exists in Core, Genesis or Forge.
- The Genesis AWS feature flag package uses AWS AppConfig with a tenant filter. Forge does not register it.

**Current chat code**

- `ChatController.cstemplate.sbn` checks only `ChatOptions.Enabled`, read from `Chat:Enabled` in configuration. It is process-wide and not per tenant.
- `ChatEnabledAttribute` is defined but not applied anywhere, so it has no runtime effect.

## Reasoning

- The chat on/off is a commercial choice per tenant, which is what Entitlements are for.
- Feature flags are for rollout and do not carry the tenant-level commercial meaning or the admin workflow.
- A global kill switch is still useful for incidents, so keep `Chat:Enabled`.

## Implementation

- Add a `chat` module and a `chat.use` feature to the manifest's entitlement catalog.
- Gate both `GET api/v1/chat/config` and `POST api/v1/chat/messages` on `IsEnabledAsync(tenant, roles, "chat.use")`, in addition to `Chat:Enabled`.
- The config endpoint returns `enabled: false` for tenants without the entitlement.

## Assumptions

- Chat is a paid product choice. If it is only a staged rollout, FeatureFlags would be the better fit and this decision should be revisited.
- Platform and tenant admin roles already exist in the auth model.
