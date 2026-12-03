# A0.7 Verification: SSE Hosting Path

**Status:** Manual verification required (deployed environment)

**Goal:** Confirm that Server-Sent Events (SSE) pass through the hosting stack without buffering.

---

## Why This Matters

The chat feature streams responses token-by-token to the browser using Server-Sent Events (SSE) from `POST /api/v1/chat/messages`.

For SSE to work correctly end-to-end:
1. The response must NOT be buffered
2. Each chunk must arrive at the browser immediately
3. The hosting stack (ALB, Lambda, API Gateway, etc.) must pass through without compression or caching

---

## Hosting Scenarios to Test

### Scenario 1: ECS + Application Load Balancer (ALB)

**Setup:**
- Application deployed to ECS behind an ALB
- ALB routes HTTP traffic to the container

**Test Steps:**
1. Deploy the print with the Chat module enabled
2. Create a conversation: `POST /api/v1/chat/messages` with a simple question
3. Monitor the network tab in the browser DevTools
4. Verify the response:
   - Content-Type: `text/event-stream`
   - Transfer-Encoding: `chunked` (not buffered)
   - Each `data:` event arrives immediately (not batched)
5. Check ALB logs for any compression or buffering

**Expected Behavior:**
- Text events arrive as they are streamed from Bedrock
- No multi-second delays between chunks
- Confirm in browser DevTools that the response is streaming (not loading all at once)

**Common Issues:**
- ALB compression enabled → disable compression for `/api/v1/chat/*`
- ALB output caching enabled → disable output cache for chat routes
- Application Response Caching middleware enabled → disable for chat routes

---

### Scenario 2: API Gateway + Lambda

**Setup:**
- Application deployed to Lambda behind API Gateway
- API Gateway routes HTTP traffic to Lambda

**Test Steps:**
1. Deploy the print to Lambda
2. Create a conversation: `POST /api/v1/chat/messages`
3. Monitor CloudWatch Logs and browser network tab
4. Verify:
   - API Gateway does NOT buffer the response
   - Lambda response streaming is enabled (requires ALB target or HTTP API, not REST API)
   - Each SSE chunk arrives in real time

**Expected Behavior:**
- Tokens appear in the browser chat window as they arrive
- CloudWatch shows streaming mode active

**Common Issues:**
- REST API Gateway (synchronous) buffers and waits for the full response → use HTTP API or ALB target
- Payload size limits → chat responses should be under 6 MB limit
- Timeout (Lambda max 15 minutes) → should not be an issue for typical chat requests

---

### Scenario 3: Local Development

**Setup:**
- Kestrel running locally or in a container
- Direct connection or through a simple reverse proxy

**Test Steps:**
1. Run the print locally: `dotnet run`
2. Use curl or a browser to test SSE:
   ```bash
   curl -N -H "Authorization: Bearer <token>" \
        -H "Content-Type: application/json" \
        -d '{"conversationId":"test","message":"Hello"}' \
        http://localhost:5000/api/v1/chat/messages
   ```
3. Verify `-N` flag works (unbuffered output)
4. Tokens should appear line-by-line in real time

**Expected Behavior:**
- Immediate text output, not batched

---

## Checklist for Manual Verification

- [ ] SSE response content-type is `text/event-stream`
- [ ] Response is NOT compressed (gzip disabled for `/api/v1/chat/*`)
- [ ] Response is NOT cached (output cache disabled for `/api/v1/chat/*`)
- [ ] Each `data:` event arrives within ~100ms of generation
- [ ] Browser DevTools shows streaming (not "loading" spinners for 10+ seconds)
- [ ] Multiple consecutive SSE events are separated by blank lines
- [ ] No buffering occurs at the ALB or API Gateway level
- [ ] Chat routes are excluded from any global compression/caching policies
- [ ] Bedrock `ConverseStream` integration works with the hosting stack

---

## Configuration Changes Required

### ASP.NET Core Host

```csharp
// Program.cs - exclude chat routes from compression and caching

var builder = WebApplication.CreateBuilder(args);

// Add response compression, but exclude chat routes
builder.Services.AddResponseCompression(options =>
{
    options.ExcludedMimeTypes.Add("text/event-stream");
    // Or use a path-based exclusion:
    // options.Excludes.Add(path => path.StartsWith("/api/v1/chat/"));
});

var app = builder.Build();

// Apply compression middleware, but it will skip chat routes
app.UseResponseCompression();

// Output cache middleware (if used): exclude chat routes
app.MapPost("/api/v1/chat/messages", ...)
   .WithName("SendMessage")
   .WithOpenApi()
   .CacheOutput(policy => policy.NoCache()); // Explicitly disable caching
```

### ALB Configuration (AWS)

- **Deregistration delay:** Ensure it doesn't buffer responses
- **Stickiness:** Not needed for SSE (stateless)
- **Health checks:** May timeout on SSE endpoint (configure longer timeout for `/api/v1/chat/messages`)
- **Compression:** Disable for `Content-Type: text/event-stream`

### API Gateway Configuration (AWS)

- If using REST API: **switch to HTTP API** or ALB target (REST API buffers responses)
- If using HTTP API: Confirm Lambda response streaming is enabled
- Payload size: Chat responses should be under 6 MB

---

## Success Criteria

✅ **SSE streaming works end-to-end when:**
1. Tokens arrive at the browser in real time
2. No multi-second delays between chunks
3. Browser DevTools shows the response is "streaming", not "loading"
4. Chat latency is dominated by Bedrock generation, not hosting buffering
5. No configuration changes are needed to ALB or API Gateway beyond excluding chat routes from compression/caching

---

## References

- [Server-Sent Events (MDN)](https://developer.mozilla.org/en-US/docs/Web/API/Server-sent_events)
- [AWS ALB Response Compression](https://docs.aws.amazon.com/elasticloadbalancing/latest/application/application-load-balancers.html#compression)
- [AWS API Gateway HTTP API (Streaming)](https://docs.aws.amazon.com/apigateway/latest/developerguide/http-api.html)
- [Bedrock ConverseStream](https://docs.aws.amazon.com/bedrock/latest/userguide/api-reference.html)

---

## Next Steps

1. Deploy the print to your target environment
2. Run the manual test steps for your hosting scenario
3. Document any issues or configuration needed
4. If SSE works without issues, A0.7 is verified ✅
5. If issues occur, escalate to DevOps or infrastructure team
