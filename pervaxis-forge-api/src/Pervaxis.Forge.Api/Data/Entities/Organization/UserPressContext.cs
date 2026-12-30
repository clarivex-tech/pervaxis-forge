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
/// Represents a user's organizational context within a Press (tenant).
/// One row per user per tenant. Stores primary department and primary role.
/// </summary>
public class UserPressContext
{
	/// <summary>
	/// Unique identifier for the context record.
	/// </summary>
	public Guid Id { get; set; }

	/// <summary>
	/// User ID (from global User table).
	/// </summary>
	[Required]
	public Guid UserId { get; set; }

	/// <summary>
	/// Tenant ID for multi-tenancy isolation.
	/// </summary>
	[Required]
	public Guid TenantId { get; set; }

	/// <summary>
	/// Primary department ID (optional).
	/// </summary>
	public Guid? DepartmentId { get; set; }

	/// <summary>
	/// Primary role ID (optional).
	/// </summary>
	public Guid? PressRoleId { get; set; }

	/// <summary>
	/// Optional JSON metadata for future extensibility.
	/// </summary>
	public Dictionary<string, object>? Metadata { get; set; }

	/// <summary>
	/// Timestamp when the context was created (UTC).
	/// </summary>
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Timestamp when the context was last updated (UTC).
	/// </summary>
	public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Soft delete timestamp. If not null, the context is logically deleted.
	/// </summary>
	public DateTime? DeletedAt { get; set; }

	// Navigation properties
	public User? User { get; set; }
	public Tenant? Tenant { get; set; }
	public Department? Department { get; set; }
	public PressRole? Role { get; set; }
	public ICollection<UserPressGroup> Groups { get; set; } = new List<UserPressGroup>();
}
