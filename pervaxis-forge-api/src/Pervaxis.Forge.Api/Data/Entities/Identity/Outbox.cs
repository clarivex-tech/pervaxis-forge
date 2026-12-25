/*
 ************************************************************************
 * Copyright (C) 2026 Clarivex Technologies Private Limited
 * All Rights Reserved.
 *
 * NOTICE: All intellectual and technical concepts contained
 * herein are proprietary to Clarivex Technologies Private Limited
 * and may be covered by Indian and Foreign Patents,
 * patents in process, and are protected by trade secret or
 * copyright law. Dissemination of this information or reproduction
 * of this material is strictly forbidden unless prior written
 * permission is obtained from Clarivex Technologies Private Limited.
 *
 * Product:   Pervaxis Platform
 * Website:   https://clarivex.tech
 ************************************************************************
 */

using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Pervaxis.Forge.Api.Data.Entities.Identity;

/// <summary>
/// Implements the transactional outbox pattern for event sourcing.
/// 
/// Events are written atomically to the database alongside entity changes,
/// then published asynchronously to SQS/SNS via a background service.
/// This ensures at-least-once event delivery and consistency between
/// the database and external systems.
/// 
/// Composite key (tenant_id, event_id) ensures tenant isolation.
/// Each event is published to its tenant-specific SQS queue by EventOutboxPublisher.
/// </summary>
public class Outbox
{
	/// <summary>
	/// Unique identifier for the event (tenant-scoped).
	/// </summary>
	[Required]
	public Guid EventId { get; set; }

	/// <summary>
	/// Tenant ID for multi-tenancy isolation.
	/// Part of the composite primary key.
	/// </summary>
	[Required]
	public Guid TenantId { get; set; }

	/// <summary>
	/// Event type (e.g., "user.created", "tenant.deleted", "membership.updated").
	/// Used by subscribers to route events to appropriate handlers.
	/// </summary>
	[Required]
	[StringLength(100)]
	public required string EventType { get; set; }

	/// <summary>
	/// Aggregate ID: the entity ID associated with this event (user_id, tenant_id, membership_id, etc.)
	/// </summary>
	[Required]
	public Guid AggregateId { get; set; }

	/// <summary>
	/// Event payload as JSON. Contains all relevant data for event subscribers.
	/// Stored as JSONB in PostgreSQL for efficient querying.
	/// </summary>
	[Required]
	public JsonDocument? Payload { get; set; }

	/// <summary>
	/// Idempotency key for deduplication. Unique across all events.
	/// Used to prevent duplicate processing if a command is retried.
	/// </summary>
	[Required]
	[StringLength(100)]
	public required string IdempotencyKey { get; set; }

	/// <summary>
	/// Timestamp when the event was created (UTC).
	/// </summary>
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Timestamp when the event was published to SQS/SNS (UTC).
	/// Null until the EventOutboxPublisher background service processes it.
	/// </summary>
	public DateTime? PublishedAt { get; set; }

	/// <summary>
	/// Number of publication attempts. Used for retry logic and observability.
	/// </summary>
	public int PublishAttempts { get; set; } = 0;

	/// <summary>
	/// Timestamp of the last failed publication attempt.
	/// Used to implement exponential backoff: only retry after delay.
	/// </summary>
	public DateTime? LastPublishAttemptAt { get; set; }
}
