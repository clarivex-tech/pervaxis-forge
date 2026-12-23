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

namespace Pervaxis.Forge.Api.Models.Responses;

/// <summary>
/// Response returned after successfully creating and registering a Frappe site for a vertical.
/// </summary>
public sealed record FrappeSiteResponse
{
	/// <summary>
	/// The full URL of the newly created Frappe site (e.g., "https://mysite.frappe.cloud").
	/// </summary>
	public required string SiteUrl { get; init; }

	/// <summary>
	/// The status of the Frappe site (e.g., "Active", "Pending").
	/// </summary>
	public required string Status { get; init; }

	/// <summary>
	/// The email of the integration user created for programmatic access to the site.
	/// </summary>
	public required string IntegrationUserId { get; init; }

	/// <summary>
	/// Timestamp when the site was created in Frappe Cloud.
	/// </summary>
	public required DateTime CreatedAt { get; init; }
}
