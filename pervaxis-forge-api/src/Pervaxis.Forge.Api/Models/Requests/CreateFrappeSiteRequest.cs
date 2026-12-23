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

namespace Pervaxis.Forge.Api.Models.Requests;

/// <summary>
/// Request to create a new Frappe site and register it for a vertical.
/// </summary>
public sealed record CreateFrappeSiteRequest
{
	/// <summary>
	/// The name of the Frappe site (e.g., "mysite"). Must be a valid DNS name component.
	/// </summary>
	public required string SiteName { get; init; }

	/// <summary>
	/// Optional Frappe Cloud product tier. Defaults to "Frappe Cloud" if not provided.
	/// </summary>
	public string? Plan { get; init; }
}
