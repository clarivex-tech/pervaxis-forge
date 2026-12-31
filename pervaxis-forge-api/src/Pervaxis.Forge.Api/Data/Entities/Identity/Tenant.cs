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
using Pervaxis.Forge.Api.Data.Entities.Organization;

namespace Pervaxis.Forge.Api.Data.Entities.Identity;

/// <summary>
/// Represents a tenant in the Pervaxis Identity Foundation. Each tenant is a logical
/// partition for multi-tenancy isolation. Tenants use composite keys (tenant_id, entity_id)
/// to ensure data isolation at the database layer.
/// </summary>
public class Tenant
{
	/// <summary>
	/// Unique identifier for the tenant.
	/// </summary>
	public Guid Id { get; set; }

	/// <summary>
	/// URL-safe slug for the tenant (e.g., "acme-corp"). Used for public identifiers.
	/// Must be unique and immutable. Slug format: lowercase alphanumeric + hyphens,
	/// 3-50 characters.
	/// </summary>
	[Required]
	[StringLength(50, MinimumLength = 3)]
	public required string Slug { get; set; }

	/// <summary>
	/// Human-friendly name for the tenant (e.g., "ACME Corporation").
	/// </summary>
	[Required]
	[StringLength(255)]
	public required string Name { get; set; }

	/// <summary>
	/// Tenant status: active (normal operations), suspended (access revoked),
	/// or archived (retained for history but inactive).
	/// </summary>
	[Required]
	[StringLength(20)]
	public string Status { get; set; } = "active"; // active | suspended | archived

	/// <summary>
	/// Frappe Company ID for integration with Frappe ERP system.
	/// Nullable; not all tenants may have Frappe integration.
	/// </summary>
	[StringLength(100)]
	public string? FrappeCompanyId { get; set; }

	/// <summary>
	/// Frappe Site URL for Frappe Cloud integration.
	/// Nullable; not all tenants may have Frappe integration.
	/// </summary>
	[StringLength(255)]
	public string? FrappeSiteUrl { get; set; }

	/// <summary>
	/// Timestamp when the tenant was created (UTC).
	/// </summary>
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Timestamp when the tenant was last updated (UTC).
	/// </summary>
	public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Soft delete timestamp. If not null, the tenant is logically deleted but retained for audit trails.
	/// </summary>
	public DateTime? DeletedAt { get; set; }

	/// <summary>
	/// Optional JSON metadata for tenant-specific configuration or extensibility.
	/// Stored as JSONB in PostgreSQL for efficient querying.
	/// </summary>
	public Dictionary<string, object>? Metadata { get; set; }

	// Navigation properties
	public ICollection<UserTenantMembership> Memberships { get; set; } = new List<UserTenantMembership>();
	public ICollection<PlatformRole> Roles { get; set; } = new List<PlatformRole>();
	public ICollection<Department> Departments { get; set; } = new List<Department>();
	public ICollection<PressRole> PressRoles { get; set; } = new List<PressRole>();
	public ICollection<PressGroup> PressGroups { get; set; } = new List<PressGroup>();
	public ICollection<UserPressContext> UserContexts { get; set; } = new List<UserPressContext>();
	public ICollection<UserPressGroup> UserGroups { get; set; } = new List<UserPressGroup>();
}
