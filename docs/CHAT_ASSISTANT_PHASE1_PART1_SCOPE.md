# Pervaxis AI Chat Assistant - Phase I Part 1 Scope

**Branch:** `feature/chat-assistant-phase1-part1`
**Status:** Approved scope for implementation

## A0 Verification Spike

- Confirm existing Core and Genesis package capabilities.
- Verify calling-user JWT forwarding through `IForgeInternalHttpClient`.
- Verify tenant and user resolution from validated claims.
- Verify in-process OpenAPI generation with Swagger disabled.
- Verify DynamoDB, Idempotency, and SSE behavior.
- Treat A0 as a blocker for implementation coding.

## Chat Foundation

- Create `Domains/Chat/` with an `IDomainModule`.
- Add the `Chat` configuration section and dependency registrations.
- Add the `x-chat-enabled` OpenAPI operation attribute and filter.

## Tool Discovery and Execution

- Generate Bedrock-style tool definitions from in-process OpenAPI.
- Expose only operations marked `x-chat-enabled: true`.
- Generate list, get, and create operations as chat-enabled by default.
- Execute read operations through `IForgeInternalHttpClient`.
- Forward the calling user's JWT and no service-account credentials.
- Never accept tenant or user identity from model output or conversation text.

## Business Operations and Write Confirmation

- Collect required fields from generated OpenAPI request schemas.
- Ask for missing fields one at a time.
- Support POST, PUT, PATCH, and DELETE confirmation cards.
- Execute writes only after an explicit Confirm button call.
- Support Cancel and 15-minute pending-action expiry.
- Integrate Genesis Idempotency for confirmation.
- Send the pending action's idempotency key downstream.

## Stubbed Chat and Knowledge Retrieval

- Implement `IChatModelClient` behind a deterministic test stub.
- Implement `IKnowledgeRetriever` with a dummy "nothing found" response.
- Build and test the complete streaming, tool, confirmation, and conversation flow.

## Security Gates

- Enforce the tenant chat switch in the backend.
- Apply atomic per-tenant monthly token reservation and limits.
- Apply the dedicated per-user chat rate-limit policy.
- Allowlist and validate every tool call.
- Cap tool calls at five per user turn.
- Reject prompt-injection attempts to change identity or bypass confirmation.

## Conversation and Persistence

- Add the DynamoDB conversation and usage tables.
- Store scoped chat history and pending actions.
- Enforce tenant/user isolation on every read and write.
- Apply configurable conversation TTL and history limits.

## Audit and Observability

- Integrate Core `IAuditLogger`.
- Audit tool calls, confirms, cancels, validation failures, and blocked requests.
- Include correlation IDs, tenant/user IDs, conversation/action IDs, masked arguments, and outcomes.
- Add OpenTelemetry chat token metrics.
- Use the print's existing logging, exception, and correlation middleware.

## Deep Chat UI

- Add a lazy-loaded Canvas chat wrapper based on Deep Chat.
- Add the application-shell launcher.
- Render SSE text, confirmation cards, limit messages, and errors.
- Use Pervaxis design tokens and light/dark themes.
- Provide text-only support for Ionic builds.
- Communicate only with `/api/v1/chat/*`.

## Forge Integration

- Generate the Chat domain and configuration for every REST print.
- Add required Genesis package and minimum-version checks.
- Generate the DynamoDB infrastructure and chat UI templates.
- Generate chat-enabled endpoint defaults and DocType-derived descriptions.

## Tests

- Tenant isolation and prompt-injection tests.
- Confirmation and repeated-confirm tests.
- Switch and token-limit tests.
- Architecture tests preventing Chat from accessing another domain or DbContext.
- Endpoint-selection evaluation set with stubbed model responses.
- Stubbed Knowledge Retriever tests, including "could not find an answer".

## Deferred to Phase I Part 2

- Live Bedrock model integration.
- Bedrock Guardrail configuration and output handling.
- Bedrock Knowledge Base and S3 connection.
- Live model and rerun of injection/poisoned-document tests.
