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

public record UpdateUserRequest(
	[StringLength(100, ErrorMessage = "FirstName must not exceed 100 characters")]
	string? FirstName = null,

	[StringLength(100, ErrorMessage = "LastName must not exceed 100 characters")]
	string? LastName = null,

	[StringLength(20, ErrorMessage = "Status must not exceed 20 characters")]
	string? Status = null
);
