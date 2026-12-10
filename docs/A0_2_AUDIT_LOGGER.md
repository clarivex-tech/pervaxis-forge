# A0.2 Core IAuditLogger: persistence and querying

**Question:** Is Core's `IAuditLogger` persistent, and can events be queried by tenant and correlation ID?

**Verdict:** **Log only.** Nothing is durably stored by Core, and there is no query method. Phase I must add a durable, queryable audit store before chat is enabled for any tenant.

## Proof

- `Core\src\Pervaxis.Core.Abstractions\Security\IAuditLogger.cs`: one member, `LogAsync(AuditEntry, CancellationToken)`. No read or query method.
- `Core\src\Pervaxis.Core.Abstractions\Security\AuditEntry.cs`: record fields include `TenantId` and `CorrelationId`, so the data needed for querying is present.
- The only implementation, `Core\src\Pervaxis.Core.Security\Audit\ImmutableAuditLogger.cs`, appends to `ImmutableAuditTrail`.
- `ImmutableAuditTrail.cs` stores entries in an in-memory `List`. Its own doc comment says it is "suitable for testing and service-lifetime audit accumulation."
- Its read members are `All`, `GetRecent(int)`, `Count` and `Verify()`. None filters by tenant or correlation ID.
- The README's `GetAll()` name is out of date; the code uses `All`.
- No DynamoDB, CloudTrail or SQL implementation exists in Core, Genesis or the Forge templates.
- The only durable output is the structured log line from `[LoggerMessage]`. Whether that line is kept depends on the host's log sink, which was not checked.

## Decision

- Phase I chat writes audit events through `IAuditLogger` and adds a durable store behind it, keyed so that tenant and correlation ID can be queried.
- The chat fails closed if audit persistence fails: no answer is returned and no usage is committed.
- Add a query path for tenant and correlation ID. Filtering in the caller over `All` is not acceptable for production.

## Open items

- Choose the durable store (for example DynamoDB with tenant partition key and correlation ID secondary index) and confirm retention.
- Confirm what the host's log sink retains, in case it is used as a second copy.
