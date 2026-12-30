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
using Pervaxis.Forge.Api.Data.Entities.Identity;

namespace Pervaxis.Forge.Api.Data.Entities.Organization;

/// <summary>
/// Represents a department within a Press (tenant).
/// Departments are organizational units within a tenant (e.g., HR, Finance, Production).
/// </summary>
public class Department
{
	/// <summary>
	/// Unique identifier for the department.
	/// </summary>
	public Guid Id { get; set; }

	/// <summary>
	/// Tenant ID for multi-tenancy isolation.
	/// </summary>
	[Required]
	public Guid TenantId { get; set; }

	/// <summary>
	/// Department name (unique per tenant).
	/// </summary>
	[Required]
	[StringLength(100)]
	public required string Name { get; set; }

	/// <summary>
	/// Department code (slug, unique per tenant).
	/// Examples: "hr", "finance", "production".
	/// </summary>
	[Required]
	[StringLength(50)]
	public required string Code { get; set; }

	/// <summary>
	/// Whether the department is active.
	/// </summary>
	public bool IsActive { get; set; } = true;

	/// <summary>
	/// Timestamp when the department was created (UTC).
	/// </summary>
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Timestamp when the department was last updated (UTC).
	/// </summary>
	public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Soft delete timestamp. If not null, the department is logically deleted.
	/// </summary>
	public DateTime? DeletedAt { get; set; }

	// Navigation properties
	public Tenant? Tenant { get; set; }
	public ICollection<UserPressContext> Users { get; set; } = new List<UserPressContext>();
}
