# Pervaxis AI Chat Assistant - Phase I A0 Verification Report

**Branch:** `feature/chat-assistant-phase1-part1`
**Status:** Source verification complete; runtime deployment checks remain blocked

## A0.1 IAIAssistant Streaming, Tools, and Guardrails

**Verdict:** Not supported by the existing abstraction.

- `IAIAssistant` exposes text, embedding, and image generation only.
- `GenerateTextAsync` is synchronous from the caller's perspective and provides no streaming callback or event stream.
- The Bedrock provider calls `InvokeModelAsync`, not `ConverseStream`.
- Tool definitions and Bedrock Guardrail attachment are not exposed by `IAIAssistant`.

**Implementation decision:**
- Build an independent `IChatModelClient` in Phase I Part 1.
- Use a deterministic stub implementation for all non-Bedrock development.
- Implement direct Bedrock Runtime integration in Phase I Part 2.

## A0.2 IAuditLogger Persistence

**Verdict:** `IAuditLogger` is available, but the current implementation is not durable.

- Core defines `IAuditLogger.LogAsync(AuditEntry, CancellationToken)`.
- `ImmutableAuditLogger` stores entries in an in-memory `ImmutableAuditTrail` with hash chaining.
- Source comments state that durable persistence requires a DynamoDB write-through or CloudTrail forwarding adapter.

**Implementation decision:**
- Phase I chat must use `IAuditLogger`.
- It must also implement a failure policy that does not permit writes if audit persistence fails.
- The chat implementation must not add `chat_audit`.
- Durable delivery remains an unresolved platform work item unless the selected runtime implementation persists the audit trail.

## A0.3 Calling-User JWT Forwarding

**Verdict:** Confirmed in Forge source.

- `JwtPropagationMiddleware` extracts the incoming Bearer token.
- `JwtPropagationHandler` assigns the same Bearer token to `IForgeInternalHttpClient` requests.
- The internal client registration includes both correlation and JWT propagation handlers.

**Implementation decision:**
- Use `IForgeInternalHttpClient` for every downstream print API call.
- Add regression tests proving that no service-account or API-key fallback is used.
- Never persist or log the token.

## A0.4 Tenant Switch

**Verdict:** Genesis FeatureFlags supports tenant-scoped evaluation.

- FeatureFlags AWS has a tenant `TenantFilter`.
- Evaluation requires a resolved `ITenantContext`.
- Unresolved tenant context fails closed.
- State tracking and metric tags are tenant-scoped.
- The Entitlements module is also available, but its semantics are role-feature oriented rather than a plain tenant chat switch.

**Implementation decision:**
- Use Genesis FeatureFlags.AWS with flag key `chat.enabled` for Phase I.
- Reuse Entitlements only if explicit add-on entitlement behavior is required later.

## A0.5 In-Process OpenAPI Generation

**Verdict:** Technically supported by ASP.NET Core and Swashbuckle, but the hosting print must be verified.

- Swagger UI middleware is optional and independently gated.
- `AddEndpointsApiExplorer` and `AddSwaggerGen` can coexist with Swagger UI disabled.
- `ISwaggerProvider.GetSwaggerAsync(documentName, host, basePath)` is the standard in-process route.

**Implementation decision:**
- Resolve `ISwaggerProvider` from DI after application startup.
- Do not fetch `/swagger`.
- Add a startup/build test that disables Swagger and still generates chat tools.

## A0.6 Tenant and User Identity

**Verdict:** Tenant and user contracts are available and claims-based resolution is required.

- Core exposes `ITenantContext`.
- Core exposes `ICurrentUserContext`.
- The chat specification's `IUserContext` should be mapped to `ICurrentUserContext`.
- Generated print tenancy tests prohibit caller-supplied `X-Tenant-ID` from overriding signed claims.

**Implementation decision:**
- Read tenant and user only from `ITenantContext` and `ICurrentUserContext`.
- Reject unresolved identities.
- Ignore all identity fields in model output and tool arguments.

## A0.7 SSE Hosting Path

**Verdict:** Not verified.

- Forge source includes Lambda hosting support.
- It also enables response compression and output caching.
- No chat route exists yet, and no hosting integration test proves SSE through the deployed path.

**Required before live chat:**
- Test ECS/ALB or API Gateway/Lambda with `POST /api/v1/chat/messages`.
- Verify chunked SSE remains unbuffered.
- Exclude chat routes from compression and output caching.
- Confirm Lambda response streaming support for the chosen deployment mode.

## A0.8 Minimum Genesis Version

**Verdict:** Existing package cache is available, but chat-specific APIs are not all published.

- FeatureFlags, Idempotency, Entitlements, and AIAssistance packages exist in current local package cache.
- Current Forge uses Genesis 3.6.0 for Entitlements and 3.8.0 as the latest resolved package in the package cache.
- `IAIAssistant` in the source abstraction has no streaming or tool-use API.

**Implementation decision:**
- Do not infer a chat minimum Genesis version yet.
- Treat direct Bedrock Runtime integration as the Phase I Part 2 model path.
- Add the minimum package/version check only after package APIs are confirmed in the release branch.

## Blocked Items

### A0 Usage Reservation and Adjustment Contract

**Verdict:** Core now provides `ITenantUsageLedger` and `UsageReservation`.

- The tenant is never passed to the ledger; it comes from verified `ITenantContext`.
- `ReserveAsync(meter, units)` atomically holds capacity for the current tenant.
- `CommitAsync(reservation, actualUnits)` records actual usage and releases unused units.
- `ReleaseAsync(reservation)` releases the whole hold after failure.
- `UsageLimitExceededException` is the over-limit result.

**A0 verification still required:**
- Confirm the ledger implementation is atomic in DynamoDB.
- Confirm reserve, commit, release, expiry, and concurrent-instance behavior.
- Confirm failures fail closed and do not permit Bedrock or downstream work.
- Confirm the ledger implementation and version available in generated REST prints.
- Confirm the warning/usage read contract, if separate from the ledger, is available.

### A0 Tenant Feature-Switch Contract

**Verdict:** Tenant feature switching is available through both Core and Genesis contracts.

- Core provides `ITenantFeatureFlags.IsEnabledAsync(TenantId, featureFlag, ...)`.
- Genesis FeatureFlags AWS implements tenant-scoped evaluation and fails closed for unresolved tenants.
- `chat.enabled` defaults off and is evaluated with the resolved tenant context.
- Entitlements are a separate role/grant contract and are not required for the primary tenant-level switch.

No live AWS deployment or Bedrock model was available during source verification. Therefore these remain blocked:

- `ConverseStream` and tool-use support on the selected Bedrock model.
- Guardrail streaming/chunk-check behavior with tool use.
- SSE end-to-end hosting behavior.
- Durable `IAuditLogger` implementation in a real print.
- Final minimum Genesis and Bedrock package versions.

## Coding Gate

### A0 Final Verification Status

### DynamoDB Atomic-Counter Blocker

**Verified blocker and probe result**

- AWS credentials and CLI access work:
  - default identity: account `198452822669`, user `anand-clarivex-admin`;
  - Pervaxis nonprod profile: account `801290477300`, region `us-east-1`.
- The table `pervaxis-tenant-usage` is now active in `us-east-1`, account `801290477300`, with on-demand billing and TTL `expiresAt`.
- The Genesis usage project has only `MonthlyUsageRules` and unit tests; it has no DynamoDB provider or `ITenantUsageLedger` implementation.
- A direct optimistic concurrency probe passed: two concurrent 2-unit holds against 8 used of 10 units produced exactly one `Success` and one `UsageLimitExceededException`.
- Final state after the probe: `used = 8`, `reserved = 2`, `monthlyLimit = 10`.

**Smallest runtime test**

1. Create or provision the usage table once.
2. Seed a tenant/month/meter row with `limit = 10`, `used = 8`, `reserved = 0`.
3. Start two `ReserveAsync("ai.chat.tokens", 2)` calls concurrently for the same current tenant and month.
4. One call succeeds and the other throws `UsageLimitExceededException`.
5. Verify the winning row has `used = 8`, `reserved = 2`, and the losing row remains unchanged.
6. Commit the winner with `actualUnits = 1`; verify `used = 9`, `reserved = 0`.
7. Release a separate hold of 2 after failure; verify `reserved = 0` and `used` is unchanged.

**Atomic DynamoDB shape**

- Read the item and compute `newUsed` and `newReserved` in application code.
- Write the new totals with a condition that stored `used` and `reserved` still equal the values read.
- A condition failure means a concurrent change occurred: read again and retry up to three attempts.
- Do not use DynamoDB arithmetic between stored numeric attributes in a condition expression.
- Commit: subtract reservation, add actual usage atomically.
- Release: subtract the reservation atomically.
- Expiry: reservations need a TTL or cleanup state so expired holds are excluded or removed by DynamoDB TTL.

**Created table**

- Account: `801290477300`
- Region: `us-east-1`
- Proposed table name: `pervaxis-tenant-usage`
- Proposed keys:
  - partition key `tenantId` (String)
  - sort key `meterMonth` (String), for example `ai.chat.tokens#2026-12`
- Billing: on-demand
- TTL attribute: `expiresAt`

| Verification item | Source result | Implementation status |
|---|---|---|
| Usage reserve/commit/release contract | `ITenantUsageLedger` and `UsageReservation` exist in Core 1.9.0; tenant is implicit and not passed. | API shape confirmed. Atomic DynamoDB reserve/commit/release rules, expiry cleanup, failure handling, and over-limit concurrency remain blocked on Genesis implementation/tests. |
| Tenant feature switch | Core `ITenantFeatureFlags` and Genesis tenant filter exist. | Confirmed that chat may read `chat.enabled` through the tenant context. Runtime backend-gate test and default-off configuration remain required. |
| Tenant context | `ClaimsTenantResolver` reads the authenticated principal and never consults request headers. | Confirmed. Domain and Chat must use `ITenantContext`/`ICurrentUserContext`; no tenant parameter or model/request tenant field may be accepted. |
| Stub model | `IChatModelClient` and a deterministic dummy implementation are planned; no source implementation exists yet in this branch. | No Bedrock call is permitted in Part I. Stub must return a stable response and pass endpoint/tool tests only. |

**Rules to confirm once Genesis ledger implementation exists**

- Reserve: hold estimated units atomically; reject the call when the monthly limit would be exceeded; make no Bedrock or downstream call after failure.
- Commit: record actual units and release unused reserved units; commit is the only path that adds actual usage.
- Release: restore the full hold after model failure or pre-model failure; never count the released hold as actual usage.
- Expiry: expired holds no longer constrain quota; tests must prove concurrent and failed calls do not leave permanent quota consumption.
- Fail closed: ledger or audit outage prevents chat execution; no request fails open.

**Stub model test report**

- The stub is not a Bedrock implementation.
- It must not call AWS, require a model ID, or expose live model configuration.
- It should support deterministic text and tool-call responses for endpoint, confirmation, injection, tenant-isolation, and limit tests.
- KB remains behind `IKnowledgeRetriever`; the Part I implementation returns no passages.

For Part I, tenant identity is sourced only from the verified-token platform tenant context.
Domain and Chat code must not accept tenant ID parameters or read tenant identity from request
fields or model text. Usage limits, feature-switch evaluation, conversation state, and audit
records must all derive tenant identity from the platform tenant context. Bedrock-specific details
remain deferred to Phase I Part II.

Per the approved scope, implementation should not begin until this A0 report is accepted. The source-level findings are sufficient to proceed with Part 1 interface stubs and deterministic tests only when runtime assumptions are explicitly accepted.
