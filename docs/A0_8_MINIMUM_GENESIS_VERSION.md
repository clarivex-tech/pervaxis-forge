# A0.8 Minimum Genesis version

**Question:** What is the minimum Genesis version for the chat assistant work?

**Decision:** **Genesis v4.0.7 (stable) or later.** It is the first stable tag with both the tenant usage ledger (reserve, commit, release) and the DynamoDB hold reclaimer.

## Proof

| Capability | Introduced | First tag containing it |
|---|---|---|
| Usage ledger reserve, commit, release (`DynamoDbTenantUsageLedger`) | PR #77 (commit 43c5b79) | v3.9.0-rc.1 (prerelease); first stable v4.0.0 |
| Hold reclaimer (`DynamoDbUsageHoldReclaimer`, `UsageHoldStore`) | PR #87 (merge 1018337) | v4.0.7 |
| Entitlements (`IEntitlementService`) | commit e8bee21 | v3.6.0 |
| Feature flags (AWS) | commit ef179d9 | v3.5.0 (earlier tags not checked) |

- `DynamoDbUsageHoldReclaimer.cs` exists on `origin/develop` and in `v4.0.7`. PR #87 is in develop, so develop includes the reclaimer. Checked with `git ls-tree` and `git merge-base --is-ancestor`.
- Core dependency: Genesis v4.0.0 through v4.0.7 use `Pervaxis.Core.Abstractions` 1.9.0, which provides `ITenantUsageLedger`, `UsageReservation` and `IAIAssistant`.

## Tag cautions

- **v4.0.8-rc.1** points at commit 4148d5d (the v4.0.6 commit), so it does not include the reclaimer. Do not use it.
- **v3.9.0-rc.1 and v4.0.0** point at the same commit (6ceb9e7). Treat v4.0.0 as the first stable.

## Open items

- Confirm the exact Core.Abstractions version the chat needs. Confirm the chat uses 1.9.0.
- Confirm Core 1.9.0 is the first release that includes `ITenantUsageLedger`. Core tags before 1.8.0 were not checked.
- Confirm the FeatureFlags tag boundary if feature flags are used.
