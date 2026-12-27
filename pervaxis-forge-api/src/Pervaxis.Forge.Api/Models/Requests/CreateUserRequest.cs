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

public record CreateUserRequest(
	[Required(ErrorMessage = "Email is required")]
	[EmailAddress(ErrorMessage = "Email must be a valid email address")]
	[StringLength(255, ErrorMessage = "Email must not exceed 255 characters")]
	string Email,

	[Required(ErrorMessage = "CognitoSub is required")]
	[StringLength(36, MinimumLength = 36, ErrorMessage = "CognitoSub must be a valid UUID (36 characters)")]
	string CognitoSub,

	[StringLength(100, ErrorMessage = "FirstName must not exceed 100 characters")]
	string? FirstName = null,

	[StringLength(100, ErrorMessage = "LastName must not exceed 100 characters")]
	string? LastName = null,

	[StringLength(20)]
	string? Status = "active"
);
