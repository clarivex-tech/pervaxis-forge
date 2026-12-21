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
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;
namespace Pervaxis.Forge.Api.Services;
public interface IAwsAccountService
{
    /// <summary>Starts creating the vertical's AWS account in the Organization (issue #394).</summary>
    /// <exception cref="ValidationException">The slug or account name is invalid.</exception>
    /// <exception cref="AwsAccountConflictException">The account name is taken or already being created.</exception>
    /// <exception cref="AwsAccountUnavailableException">Account creation is not set up or AWS cannot be reached.</exception>
    Task<AwsAccountRequestResponse> CreateAsync(CreateAwsAccountRequest request, CancellationToken ct = default);

    /// <summary>
    /// Makes sure the account is one Forge created for this vertical (its tags) and moves it from the root into the
    /// forge-verticals OU, the only place the bootstrap workflow can reach (issue #395). Safe to repeat.
    /// </summary>
    /// <exception cref="ValidationException">The account ID is malformed, or the account is not Forge's for this vertical.</exception>
    /// <exception cref="AwsAccountUnavailableException">Account creation is not set up or AWS cannot be reached.</exception>
    Task PrepareForBootstrapAsync(string accountId, string verticalSlug, CancellationToken ct = default);

    /// <summary>Reads a creation request. Returns null when AWS does not know the request ID.</summary>
    /// <exception cref="ValidationException">The request ID is malformed.</exception>
    /// <exception cref="AwsAccountUnavailableException">Account creation is not set up or AWS cannot be reached.</exception>
    Task<AwsAccountRequestResponse?> GetRequestAsync(string requestId, CancellationToken ct = default);
}
