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

public interface IGenerationService
{
    Task<GenerationResult> GenerateAsync(GenerationRequest request, string generatedBy, CancellationToken ct = default);
    Task<byte[]> GenerateZipAsync(GenerationRequest request, CancellationToken ct = default);
    Task<BatchGenerationResult> GenerateBatchAsync(BatchGenerationRequest request, CancellationToken ct = default);
    Task<ValidationPreviewResult> ValidateAsync(GenerationRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<GenerationAuditEntry>> GetAuditLogAsync(string verticalSlug, CancellationToken ct = default);
    Task<IReadOnlyList<GeneratedServiceResponse>> ListGeneratedServicesAsync(string verticalSlug, CancellationToken ct = default);
    Task<(byte[] Zip, GeneratedServiceResponse Service)> RegenerateAsync(string verticalSlug, Guid serviceId, CancellationToken ct = default);

    /// <summary>
    /// Generates the default BFF (RestApi) and UI (Monolithic) prints from the vertical's enrolled data and
    /// pushes both to the Forge GitHub organization as <c>{slug}-bff</c> and <c>{slug}-ui</c>.
    /// Idempotent: returns existing repository data when a service record already exists (spec #290).
    /// </summary>
    /// <exception cref="KeyNotFoundException">The vertical does not exist.</exception>
    /// <exception cref="PrintRepositoryException">GitHub refused to create a repository.</exception>
    Task<QuickStartResult> QuickStartAsync(string verticalSlug, QuickStartRequest request, string generatedBy, CancellationToken ct = default);
}
