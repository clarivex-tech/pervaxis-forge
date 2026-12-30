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
/// Represents an operational role within a Press (tenant).
/// Roles define permissions for users working within a Press.
/// Each role has a list of permissions stored as a JSON array.
/// </summary>
public class PressRole
{
	/// <summary>
	/// Unique identifier for the role.
	/// </summary>
	public Guid Id { get; set; }

	/// <summary>
	/// Tenant ID for multi-tenancy isolation.
	/// </summary>
	[Required]
	public Guid TenantId { get; set; }

	/// <summary>
	/// Role name (unique per tenant).
	/// Examples: "Manager", "Supervisor", "Operator", "Viewer".
	/// </summary>
	[Required]
	[StringLength(100)]
	public required string Name { get; set; }

	/// <summary>
	/// List of permissions granted by this role.
	/// Stored as JSONB in PostgreSQL.
	/// Examples: ["users:read", "users:write", "reports:export", "print:execute"].
	/// </summary>
	public List<string>? Permissions { get; set; }

	/// <summary>
	/// Timestamp when the role was created (UTC).
	/// </summary>
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Timestamp when the role was last updated (UTC).
	/// </summary>
	public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

	// Navigation properties
	public Tenant? Tenant { get; set; }
	public ICollection<UserPressContext> Users { get; set; } = new List<UserPressContext>();
}
