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
/// Represents a role in the Pervaxis Identity Foundation. Roles define permissions
/// for users within a tenant (or platform-wide for PlatformAdmin).
/// 
/// Three role types:
/// - PlatformAdmin: Global Forge admin (can manage all tenants, verticals, etc.)
/// - TenantAdmin: Can manage users and configuration within a specific tenant
/// - TenantUser: Standard user with read-only access within a tenant
/// </summary>
public class PlatformRole
{
	/// <summary>
	/// Unique identifier for the role.
	/// </summary>
	public Guid Id { get; set; }

	/// <summary>
	/// Role name (enumerated): PlatformAdmin, TenantAdmin, TenantUser.
	/// </summary>
	[Required]
	[StringLength(50)]
	public required string Name { get; set; } // PlatformAdmin | TenantAdmin | TenantUser

	/// <summary>
	/// Tenant ID for tenant-scoped roles (TenantAdmin, TenantUser).
	/// Null for platform-wide roles (PlatformAdmin).
	/// </summary>
	public Guid? TenantId { get; set; }

	/// <summary>
	/// Permissions granted by this role, stored as a JSON array of permission codes.
	/// Example: ["tenants:read", "users:write", "memberships:delete"]
	/// </summary>
	public List<string>? Permissions { get; set; }

	/// <summary>
	/// Timestamp when the role was created (UTC).
	/// </summary>
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	// Navigation properties
	public Tenant? Tenant { get; set; }
	public ICollection<UserTenantMembership> Memberships { get; set; } = new List<UserTenantMembership>();
}
