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
/// Represents a user's membership in an operational group within a Press (tenant).
/// N:M relationship between users and groups.
/// </summary>
public class UserPressGroup
{
	/// <summary>
	/// Unique identifier for the membership record.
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
	/// Press group ID.
	/// </summary>
	[Required]
	public Guid PressGroupId { get; set; }

	/// <summary>
	/// Timestamp when the user joined the group (UTC).
	/// </summary>
	public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Soft delete timestamp. If not null, the user is removed from the group.
	/// </summary>
	public DateTime? DeletedAt { get; set; }

	// Navigation properties
	public User? User { get; set; }
	public Tenant? Tenant { get; set; }
	public UserPressContext? UserContext { get; set; }
	public PressGroup? Group { get; set; }
}
