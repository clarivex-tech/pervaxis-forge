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

public record CreateMembershipRequest(
	[Required(ErrorMessage = "UserId is required")]
	Guid UserId,

	[Required(ErrorMessage = "TenantId is required")]
	Guid TenantId,

	[Required(ErrorMessage = "RoleId is required")]
	Guid RoleId,

	[StringLength(255, ErrorMessage = "ActivatedBy must not exceed 255 characters")]
	string? ActivatedBy = null
);
