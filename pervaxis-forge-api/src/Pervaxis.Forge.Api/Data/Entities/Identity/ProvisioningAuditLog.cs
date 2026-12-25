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
/// Audit log for provisioning operations across external systems.
/// Tracks user provisioning in AWS Cognito, Frappe, and other integrations.
/// 
/// Used for observability, debugging, and compliance audits.
/// Each log entry represents one provisioning action (e.g., "Create user in Cognito").
/// 
/// Retention: Retained indefinitely for audit compliance.
/// </summary>
public class ProvisioningAuditLog
{
	/// <summary>
	/// Unique identifier for the audit log entry.
	/// </summary>
	public Guid Id { get; set; }

	/// <summary>
	/// Tenant ID for multi-tenancy isolation (part of Outbox composite FK).
	/// </summary>
	[Required]
	public Guid TenantId { get; set; }

	/// <summary>
	/// Foreign key to the event that triggered this provisioning (part of Outbox composite FK).
	/// </summary>
	[Required]
	public Guid EventId { get; set; }

	/// <summary>
	/// Component being provisioned: Press (Identity db), Cognito (AWS IAM), Frappe (ERP system).
	/// </summary>
	[Required]
	[StringLength(50)]
	public required string Component { get; set; } // Press | Cognito | Frappe

	/// <summary>
	/// Status of the provisioning operation: pending, success, or failed.
	/// </summary>
	[Required]
	[StringLength(20)]
	public string Status { get; set; } = "pending"; // pending | success | failed

	/// <summary>
	/// Error code if status is "failed" (e.g., "COGNITO_USER_ALREADY_EXISTS", "FRAPPE_API_ERROR").
	/// Null if status is "success" or "pending".
	/// </summary>
	[StringLength(100)]
	public string? ErrorCode { get; set; }

	/// <summary>
	/// Human-readable error message if status is "failed".
	/// Null if status is "success" or "pending".
	/// Note: Never log sensitive data (passwords, tokens, emails in some contexts).
	/// </summary>
	[StringLength(1000)]
	public string? ErrorMessage { get; set; }

	/// <summary>
	/// Number of retry attempts for this provisioning operation.
	/// Used for exponential backoff: only retry after delay, max 3 attempts.
	/// </summary>
	public int RetryCount { get; set; } = 0;

	/// <summary>
	/// Timestamp when the provisioning operation was executed (UTC).
	/// </summary>
	public DateTime Timestamp { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Duration of the provisioning operation in milliseconds.
	/// Used for SLA monitoring and performance analysis.
	/// </summary>
	public int? DurationMs { get; set; }

	// Navigation properties
	public Outbox? Outbox { get; set; }
}
