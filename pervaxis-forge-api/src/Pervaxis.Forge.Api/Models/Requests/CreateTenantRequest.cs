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

namespace Pervaxis.Forge.Api.Models.Requests;

public record CreateTenantRequest(
	[Required(ErrorMessage = "Slug is required")]
	[StringLength(50, MinimumLength = 3, ErrorMessage = "Slug must be between 3 and 50 characters")]
	[RegularExpression(@"^[a-z0-9-]+$", ErrorMessage = "Slug must contain only lowercase letters, numbers, and hyphens")]
	string Slug,

	[Required(ErrorMessage = "Name is required")]
	[StringLength(255, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 255 characters")]
	string Name,

	[StringLength(100)]
	string? FrappeCompanyId = null,

	[StringLength(255, ErrorMessage = "Frappe Site URL must not exceed 255 characters")]
	string? FrappeSiteUrl = null,

	[StringLength(20)]
	string? Status = "active"
);
