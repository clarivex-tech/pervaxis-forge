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
/// Represents the many-to-many relationship between users and tenants.
/// A user can be a member of multiple tenants, each with a specific role.
/// Memberships track the join date, activation status, and who initiated the membership.
/// </summary>
public class UserTenantMembership
{
	/// <summary>
	/// Unique identifier for the membership record.
	/// </summary>
	public Guid Id { get; set; }

	/// <summary>
	/// Foreign key to the user. Required.
	/// </summary>
	[Required]
	public Guid UserId { get; set; }

	/// <summary>
	/// Foreign key to the tenant. Required.
	/// </summary>
	[Required]
	public Guid TenantId { get; set; }

	/// <summary>
	/// Foreign key to the role assigned to this membership. Required.
	/// </summary>
	[Required]
	public Guid RoleId { get; set; }

	/// <summary>
	/// Membership status: active (user is a member), suspended (access revoked),
	/// or revoked (membership terminated, cannot be restored).
	/// </summary>
	[Required]
	[StringLength(20)]
	public string Status { get; set; } = "active"; // active | suspended | revoked

	/// <summary>
	/// Timestamp when the user joined the tenant (UTC).
	/// </summary>
	public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Name or email of the person/system that activated or created this membership.
	/// Used for audit trails.
	/// </summary>
	[StringLength(255)]
	public string? ActivatedBy { get; set; }

	/// <summary>
	/// Optional JSON metadata for membership-specific configuration or extensibility.
	/// </summary>
	public Dictionary<string, object>? Metadata { get; set; }

	// Navigation properties
	public User? User { get; set; }
	public Tenant? Tenant { get; set; }
	public PlatformRole? Role { get; set; }
}
