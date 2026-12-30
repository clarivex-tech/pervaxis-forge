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

public record UpdateTenantRequest(
	[StringLength(255, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 255 characters")]
	string? Name = null,

	[StringLength(20, ErrorMessage = "Status must not exceed 20 characters")]
	string? Status = null,

	[StringLength(100)]
	string? FrappeCompanyId = null,

	[StringLength(255, ErrorMessage = "Frappe Site URL must not exceed 255 characters")]
	string? FrappeSiteUrl = null
);
