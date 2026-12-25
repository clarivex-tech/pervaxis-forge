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
/// Represents a user in the Pervaxis Identity Foundation. Users are platform-global
/// (not tenant-specific) and can be members of multiple tenants. User identities are
/// anchored to AWS Cognito via the cognito_sub attribute.
/// </summary>
public class User
{
	/// <summary>
	/// Unique identifier for the user (Press database primary key).
	/// </summary>
	public Guid Id { get; set; }

	/// <summary>
	/// User email address. Used as a natural key for user lookup and login.
	/// Must be unique and valid according to RFC 5321/5322.
	/// </summary>
	[Required]
	[EmailAddress]
	[StringLength(255)]
	public required string Email { get; set; }

	/// <summary>
	/// User first name.
	/// </summary>
	[StringLength(100)]
	public string? FirstName { get; set; }

	/// <summary>
	/// User last name.
	/// </summary>
	[StringLength(100)]
	public string? LastName { get; set; }

	/// <summary>
	/// AWS Cognito subject identifier (cognito:sub claim from JWT token).
	/// Links the Press user to the Cognito identity provider.
	/// Must be a valid UUID (AWS Cognito format).
	/// </summary>
	[Required]
	[StringLength(36)] // UUID format
	public required string CognitoSub { get; set; }

	/// <summary>
	/// User status: active (normal operations), suspended (access revoked),
	/// or deleted (marked for deletion, soft-deleted with DeletedAt).
	/// </summary>
	[Required]
	[StringLength(20)]
	public string Status { get; set; } = "active"; // active | suspended | deleted

	/// <summary>
	/// Timestamp when the user was created (UTC).
	/// </summary>
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Timestamp when the user was last updated (UTC).
	/// </summary>
	public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Soft delete timestamp. If not null, the user is logically deleted but retained
	/// for audit trails and data recovery. Associated tenant memberships are also marked as revoked.
	/// </summary>
	public DateTime? DeletedAt { get; set; }

	/// <summary>
	/// Optional JSON metadata for user-specific configuration, preferences, or extensibility.
	/// Stored as JSONB in PostgreSQL.
	/// </summary>
	public Dictionary<string, object>? Metadata { get; set; }

	// Navigation properties
	public ICollection<UserTenantMembership> Memberships { get; set; } = new List<UserTenantMembership>();
}
