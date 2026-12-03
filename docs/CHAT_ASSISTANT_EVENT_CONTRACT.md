# Chat Assistant Backend Event Contract

This contract defines the server-to-browser events and action endpoints used by the Phase I chat flow. It keeps confirmation actions separate from assistant text and makes confirmation dependent on an authenticated user tap.

## Message stream

`POST /api/v1/chat/messages` returns `text/event-stream`. The server sends UTF-8 SSE frames and does not cache or compress the response.

### Assistant text

Text uses the default SSE `message` event for compatibility with the current stream. Each `data` value is JSON:

```text
data: {"text":"The answer so far"}

data: [DONE]

```

`text` is plain text, not trusted HTML. The client must render it as text. The stream may contain multiple text frames followed by one `[DONE]` sentinel.

### Confirmation required

A proposed write action is sent only after the server validates the tool and arguments, persists the pending action, and prepares its complete human-readable summary. It is not streamed token by token.

```text
event: confirmation_required
data: {"actionId":"server-generated-id","summary":"Update the billing contact","expiresAt":"2026-12-03T12:15:00Z"}

```

The client treats `actionId` as an opaque identifier. It displays the summary and offers Confirm and Cancel controls; it never sends proposed arguments or an idempotency key.

## Action endpoints

| Method | Route | Behavior |
|---|---|---|
| `POST` | `/api/v1/chat/actions/{actionId}/confirm` | Authenticated user tap to execute the stored pending action. The server verifies ownership, pending status, and expiry, then uses Genesis Idempotency for the downstream write. |
| `POST` | `/api/v1/chat/actions/{actionId}/cancel` | Authenticated user tap to cancel the stored pending action. |

Both operations derive tenant and user identity from the validated authentication context. Model output, event payloads, and request bodies cannot confirm an action or override identity. Repeated confirmation is rejected and cannot repeat the downstream write.

## Client behavior

- Treat an unknown event name as unsupported; do not infer an action from assistant text.
- Render `confirmation_required` only when it arrives as that named server event.
- Confirm and Cancel controls call the corresponding endpoint with only the opaque `actionId`.
- Show a limit or service error through the existing error state; never retry a write automatically.
- A pending action expires after 15 minutes. A completed, cancelled, or expired action cannot be confirmed.

## Implementation boundary

The Phase I Part I generator currently emits text-only stub SSE. The confirmation event and action endpoints are contract-only until the pending-action store, idempotency integration, and write-tool execution are implemented. The UI must not treat a text response as a confirmation.
