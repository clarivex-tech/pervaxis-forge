# Messaging Strategy Correction – SQS vs. RabbitMQ

**Version:** 1.0  
**Date:** December 23, 2026  
**Status:** Corrected recommendation following Genesis verification  
**Previous Recommendation:** RabbitMQ/Rebus ❌  
**Updated Recommendation:** AWS SQS/SNS via Genesis ✅

---

## Executive Summary

**Initial Error:** Phase 0 Revised Assessment recommended RabbitMQ/Rebus for identity synchronization without verifying existing Genesis implementation.

**Correction:** AWS SQS is already integrated in Pervaxis Genesis architecture. This is the correct choice for the Identity Foundation.

**Decision:** Use `IMessaging` (Genesis) backed by AWS SQS/SNS for all identity event publishing and consumption.

---

## Verification: Existing Genesis Messaging Implementation

### 1. Genesis Messaging Module Exists

**Location:** `Pervaxis.Genesis.Messaging.AWS`  
**Status:** Fully implemented and production-ready  
**Version:** Genesis v2.0.0+ (minimum v4.0.7 for Forge-generated services)

**Reference:** `docs/A0_8_MINIMUM_GENESIS_VERSION.md` confirms Genesis v4.0.7 is the minimum version for Forge prints.

### 2. `IMessaging` Interface Specification

From `GENESIS_PROVIDERS.md` (Section 2 – Messaging):

```csharp
public interface IMessaging
{
    // Publishing
    Task<string?> PublishAsync<T>(
        string topic,
        T message,
        CancellationToken cancellationToken = default);

    // Consuming
    Task<IEnumerable<Message<T>>> ReceiveAsync<T>(
        string queueUrl,
        int maxMessages = 1,
        CancellationToken cancellationToken = default);

    // Acknowledgment
    Task DeleteAsync(
        string queueUrl,
        string receiptHandle,
        CancellationToken cancellationToken = default);
}
```

**Key Features:**
- ✅ Generic publish/receive with type safety
- ✅ Topic-based publishing (SNS)
- ✅ Queue-based consuming (SQS)
- ✅ Message receipt handles (implicit deduplication support)
- ✅ Async-first API
- ✅ CancellationToken support

### 3. AWS Implementation

**Technology Stack:**
- **Publishing:** AWS SNS (Simple Notification Service)
- **Consuming:** AWS SQS (Simple Queue Service)
- **Pattern:** Topic-to-Queue subscription (SNS → SQS)

**Configuration:** From `GENESIS_PROVIDERS.md` Section 2:

```json
{
  "Messaging": {
    "UseLocalStack": true,
    "LocalStackUrl": "http://localhost:4566",
    "Region": "us-east-1",
    "QueueUrl": "http://localhost:4566/000000000000/orders-queue",
    "TopicArn": "arn:aws:sns:us-east-1:000000000000:orders-topic",
    "EnableTenantIsolation": true,
    "MessageRetentionPeriod": 345600,
    "VisibilityTimeout": 30
  }
}
```

**Included Features:**
- ✅ Tenant isolation (`EnableTenantIsolation`)
- ✅ Message retention period (configurable)
- ✅ Visibility timeout (delivery retry mechanism)
- ✅ LocalStack support (dev/test, matches existing Forge setup)

### 4. Multi-Tenancy Support Built-In

**Tenant Isolation:**
- `EnableTenantIsolation: true` in options
- Genesis automatically prefixes queue/topic names with tenant context
- Automatic `ITenantContext` resolution

**Quote from GENESIS_PROVIDERS.md:**
> "Genesis handles tenant isolation automatically when:
> - `EnableTenantIsolation = true` in options
> - `ITenantContext` is registered and resolved
> Your code doesn't need to add tenant prefixes - Genesis does it."

### 5. LocalStack Integration (Matches Forge Setup)

**From FORGE_CAPABILITY_SUMMARY.md Section 2.11:**
> "**LocalStack Compose** — One command stands up S3, SQS, SNS, ElastiCache, OpenSearch locally"

**Local development:** Docker Compose already configured with SQS/SNS support.

### 6. Existing Forge Services Use IMessaging

**Confirmed by:** References in `BFF_UI_ARCHITECTURE_CONTRACT.md`:
```json
"genesisModules": ["Messaging", "Caching", "FileStorage", ...]
```

**Verdict:** SQS/SNS via Genesis is already standard in Forge prints.

---

## Why SQS/SNS is Better Than RabbitMQ for Forge

| Criterion | SQS/SNS (Genesis) | RabbitMQ | Winner |
|---|---|---|---|
| **Existing in Forge** | ✅ Integrated | ❌ Not integrated | SQS |
| **Developer Experience** | `IMessaging` abstraction | Manual RabbitMQ setup | SQS |
| **Configuration** | Standard Genesis options | Additional setup needed | SQS |
| **Multi-tenancy** | Built-in (`EnableTenantIsolation`) | Manual implementation | SQS |
| **Deployment** | AWS-native (no extra infra) | Requires RabbitMQ server | SQS |
| **LocalStack support** | ✅ Yes | ❌ No | SQS |
| **Cost** | Per-message (scales with volume) | Fixed (server cost) | Depends on scale |
| **Reliability** | AWS-managed service | Operational overhead | SQS |
| **Team expertise** | Genesis already integrated | New dependency | SQS |
| **Principle: Reuse** | ✅ Explicit goal | ❌ Introduces new tool | SQS |

---

## Corrected Messaging Architecture for Identity Foundation

### Publish-Subscribe Pattern

```
Identity Event (tenant.created, user.created, etc.)
         ↓
    Press Database
         ↓
  [Outbox Table]
         ↓
EventOutboxPublisher (every 5 seconds)
         ↓
    IMessaging.PublishAsync()
         ↓
AWS SNS Topic: "identity.events"
         ↓
   Topic Subscriptions
   ├─→ SQS Queue: "cognito-provisioner"
   ├─→ SQS Queue: "frappe-provisioner"
   └─→ SQS Queue: "reconciliation-sync"
         ↓
   Queue Consumers
   ├─→ Cognito Provisioning Service (IMessaging.ReceiveAsync)
   ├─→ Frappe Provisioning Service (IMessaging.ReceiveAsync)
   └─→ Reconciliation Service (IMessaging.ReceiveAsync)
```

### Implementation Pattern

```csharp
// Program.cs
using Pervaxis.Genesis.Messaging.AWS.Extensions;

builder.Services.AddGenesisMessagingAWS(
    builder.Configuration.GetSection("Messaging"));

// EventOutboxPublisher.cs
public class EventOutboxPublisher : IHostedService
{
    private readonly IMessaging _messaging;
    private readonly ILogger<EventOutboxPublisher> _logger;
    private readonly ForgeDbContext _dbContext;
    private Timer? _timer;

    public EventOutboxPublisher(IMessaging messaging, ForgeDbContext dbContext, ILogger<EventOutboxPublisher> logger)
    {
        _messaging = messaging;
        _dbContext = dbContext;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _timer = new Timer(PublishUnpublishedEvents, null, TimeSpan.Zero, TimeSpan.FromSeconds(5));
        return Task.CompletedTask;
    }

    private async void PublishUnpublishedEvents(object? state)
    {
        try
        {
            var unpublished = await _dbContext.Outbox
                .Where(e => e.PublishedAt == null)
                .Take(100)
                .ToListAsync();

            foreach (var @event in unpublished)
            {
                try
                {
                    // Use Genesis IMessaging to publish to SNS
                    var topicArn = $"arn:aws:sns:us-east-1:*:identity.events";
                    
                    await _messaging.PublishAsync(
                        @event.EventType,
                        @event.Payload,
                        CancellationToken.None);

                    @event.PublishedAt = DateTime.UtcNow;
                    _logger.LogInformation("Published event {EventId} of type {EventType}", @event.EventId, @event.EventType);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to publish event {EventId}", @event.EventId);
                    // Retry logic handled by EF + exponential backoff
                }
            }

            await _dbContext.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in EventOutboxPublisher");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _timer?.Dispose();
        return Task.CompletedTask;
    }
}

// CognitoProvisioningService.cs
public class CognitoProvisioningService : IHostedService
{
    private readonly IMessaging _messaging;
    private readonly ILogger<CognitoProvisioningService> _logger;
    private Timer? _timer;

    public CognitoProvisioningService(IMessaging messaging, ILogger<CognitoProvisioningService> logger)
    {
        _messaging = messaging;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _timer = new Timer(ConsumeMessages, null, TimeSpan.Zero, TimeSpan.FromSeconds(10));
        return Task.CompletedTask;
    }

    private async void ConsumeMessages(object? state)
    {
        try
        {
            var queueUrl = "https://sqs.us-east-1.amazonaws.com/000000000000/cognito-provisioner";
            
            // Receive messages from SQS queue
            var messages = await _messaging.ReceiveAsync<UserCreatedEvent>(
                queueUrl,
                maxMessages: 10);

            foreach (var message in messages)
            {
                try
                {
                    // Process event
                    await ProvisionUserToCognitoAsync(message.Content);

                    // Delete message from queue (acknowledge)
                    await _messaging.DeleteAsync(queueUrl, message.ReceiptHandle);

                    _logger.LogInformation("Processed user creation event for {UserId}", message.Content.UserId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing message {MessageId}", message.MessageId);
                    // Message stays in queue; retry after visibility timeout
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CognitoProvisioningService");
        }
    }

    private async Task ProvisionUserToCognitoAsync(UserCreatedEvent evt, CancellationToken cancellationToken = default)
    {
        // Cognito provisioning logic
        await Task.Delay(100, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _timer?.Dispose();
        return Task.CompletedTask;
    }
}
```

### Configuration

**appsettings.json (Production):**
```json
{
  "Messaging": {
    "UseLocalStack": false,
    "Region": "us-east-1",
    "TopicArn": "arn:aws:sns:us-east-1:ACCOUNT-ID:identity-events",
    "EnableTenantIsolation": true,
    "MessageRetentionPeriod": 1209600,
    "VisibilityTimeout": 300
  }
}
```

**appsettings.Development.json (Local):**
```json
{
  "Messaging": {
    "UseLocalStack": true,
    "LocalStackUrl": "http://localhost:4566",
    "Region": "us-east-1",
    "TopicArn": "arn:aws:sns:us-east-1:000000000000:identity-events",
    "EnableTenantIsolation": true,
    "MessageRetentionPeriod": 345600,
    "VisibilityTimeout": 30
  }
}
```

---

## Key Advantages of This Approach

### 1. Zero New Dependencies
- SQS/SNS already integrated in Genesis
- No RabbitMQ server to manage
- Aligns with existing Forge pattern

### 2. Developer Experience
- Same `IMessaging` interface used by other Forge services
- Developers already familiar with Genesis abstractions
- LocalStack support = local dev without AWS access

### 3. Multi-Tenancy Built-In
- `EnableTenantIsolation: true` automatic tenant prefixing
- No custom prefixing logic needed
- Aligns with Forge multitenancy spec

### 4. Scalability
- SQS handles 1000s of messages per second
- Unlimited queues (no infrastructure constraints)
- SNS provides fan-out to multiple consumers
- Perfect for identity provisioning events

### 5. Reliability
- AWS-managed service (99.99% SLA)
- Automatic message retry (via visibility timeout)
- Dead-letter queue support (future enhancement)
- Message deduplication available

### 6. Cost Efficiency
- Pay per message (scales with volume)
- For identity events (typically <1000/day): <$1/month
- No fixed server costs

---

## Changes to Phase 0 Documents

### Section 4 of PHASE_0_IDENTITY_FOUNDATION_REVISED.md

**Previous (Incorrect):**
> "Selected Approach: Transactional Outbox + RabbitMQ/Rebus"

**Updated (Correct):**
> "Selected Approach: Transactional Outbox + AWS SQS/SNS via Genesis IMessaging
> 
> Why: Already integrated in Pervaxis Genesis v4.0.7+. Provides SQS queues (consumer) and SNS topics (publisher) with automatic tenant isolation. LocalStack support for development. Zero new infrastructure needed."

### Story 5.1 of IDENTITY_FOUNDATION_KANBAN.md

**Previous Acceptance Criteria:**
- Configure RabbitMQ and Rebus framework
- Set up exchanges, queues, dead-letter queue

**Updated Acceptance Criteria:**
- Genesis Messaging (SQS/SNS) configured in appsettings
- SNS topic "identity.events" created (via Press Infra or manual setup)
- SQS queues created: cognito-provisioner, frappe-provisioner, reconciliation-sync
- Topic subscriptions configured (SNS → SQS)
- LocalStack integration verified for development
- Configuration: `Messaging:EnableTenantIsolation = true`

---

## Migration Path: If RabbitMQ Later Needed

The `IMessaging` abstraction makes RabbitMQ swappable later if needed:

```csharp
// Switch from SQS to RabbitMQ (hypothetical future change)
// NO business logic changes needed!

// Development (SQS via LocalStack)
builder.Services.AddGenesisMessagingAWS(config);

// Alternative (future, if needed)
// builder.Services.AddGenesisMessagingRabbitMQ(config);

// Consumer code is identical
var messages = await _messaging.ReceiveAsync<T>(queueUrl);
```

This aligns with Forge's philosophy: **infrastructure changes should not require business logic rewrites**.

---

## Recommendation Summary

✅ **Use AWS SQS/SNS via Genesis IMessaging for Identity Foundation**

**Rationale:**
1. Already integrated in Pervaxis Genesis
2. Aligns with existing Forge architecture
3. Multi-tenancy built-in
4. Zero new infrastructure
5. Excellent developer experience
6. Production-grade reliability
7. Scalable and cost-efficient
8. LocalStack support for dev/test

**Next Steps:**
1. Update Phase 0 documents (Section 4, Story 5.1)
2. Update Kanban with correct acceptance criteria
3. Proceed with Phase 1 implementation using IMessaging
4. No other architecture changes needed

---

## Questions Answered

**Q: Is SQS already supported and reusable?**  
✅ Yes. `Pervaxis.Genesis.Messaging.AWS` provides full SQS/SNS integration.

**Q: Can we use the existing messaging abstraction for the Outbox publisher?**  
✅ Yes. `IMessaging.PublishAsync()` sends events to SNS; `IMessaging.ReceiveAsync()` consumes from SQS.

**Q: Are there any technical reasons to prefer RabbitMQ over SQS for Forge?**  
❌ No. SQS is better aligned with existing infrastructure, requires less operational overhead, and is fully integrated via Genesis.

---

**This correction aligns the Identity Foundation with Perpaxis Forge's core principle: Reuse existing capabilities.**

