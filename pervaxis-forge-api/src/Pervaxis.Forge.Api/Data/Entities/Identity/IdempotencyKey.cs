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

namespace Pervaxis.Forge.Api.Data.Entities.Identity;

/// <summary>
/// Tracks event handler processing for idempotency.
/// 
/// When an Outbox event is published to SQS/SNS, consumers process it via event handlers.
/// This table ensures that if a handler processes an event multiple times (due to SQS retries,
/// network failures, etc.), the event's side effects are executed only once.
/// 
/// Composite key (event_id, handler_name) allows the same event to be processed by multiple handlers
/// independently, while ensuring each handler processes the event exactly once.
/// </summary>
public class IdempotencyKey
{
	/// <summary>
	/// Tenant ID for multi-tenancy isolation (part of Outbox composite FK).
	/// </summary>
	[Required]
	public Guid TenantId { get; set; }

	/// <summary>
	/// Foreign key to the event that was processed (part of Outbox composite FK).
	/// </summary>
	[Required]
	public Guid EventId { get; set; }

	/// <summary>
	/// Name of the event handler that processed this event (e.g., "CognitoUserProvisioner", "FrappeUserSyncHandler").
	/// Used to identify which handler has processed this event.
	/// </summary>
	[Required]
	[StringLength(255)]
	public required string HandlerName { get; set; }

	/// <summary>
	/// Timestamp when the event was processed by the handler (UTC).
	/// </summary>
	public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;

	// Navigation properties
	public Outbox? Outbox { get; set; }
}
