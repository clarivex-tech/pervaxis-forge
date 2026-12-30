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
/// Represents an operational group within a Press (tenant).
/// Groups are used for operational assignments and access control.
/// Examples: "Print Operators", "Report Reviewers", "Approvers".
/// </summary>
public class PressGroup
{
	/// <summary>
	/// Unique identifier for the group.
	/// </summary>
	public Guid Id { get; set; }

	/// <summary>
	/// Tenant ID for multi-tenancy isolation.
	/// </summary>
	[Required]
	public Guid TenantId { get; set; }

	/// <summary>
	/// Group name (unique per tenant).
	/// </summary>
	[Required]
	[StringLength(100)]
	public required string Name { get; set; }

	/// <summary>
	/// Group code (slug, unique per tenant).
	/// Examples: "print-operators", "report-reviewers".
	/// </summary>
	[Required]
	[StringLength(50)]
	public required string Code { get; set; }

	/// <summary>
	/// Whether the group is active.
	/// </summary>
	public bool IsActive { get; set; } = true;

	/// <summary>
	/// Timestamp when the group was created (UTC).
	/// </summary>
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Timestamp when the group was last updated (UTC).
	/// </summary>
	public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

	/// <summary>
	/// Soft delete timestamp. If not null, the group is logically deleted.
	/// </summary>
	public DateTime? DeletedAt { get; set; }

	// Navigation properties
	public Tenant? Tenant { get; set; }
	public ICollection<UserPressGroup> Members { get; set; } = new List<UserPressGroup>();
}
