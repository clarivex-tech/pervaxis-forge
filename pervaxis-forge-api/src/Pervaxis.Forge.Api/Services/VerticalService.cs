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

using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Entities;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Engine.Naming;

using EntityTechDefaults = Pervaxis.Forge.Api.Data.Entities.VerticalTechDefaults;

namespace Pervaxis.Forge.Api.Services;

public sealed class VerticalService(
    ForgeDbContext db,
    Microsoft.Extensions.Options.IOptions<Pervaxis.Forge.Api.Models.Configuration.ForgeGitHubOptions>? gitHubOptions = null) : IVerticalService
{
    public async Task<VerticalResponse> EnrollAsync(
        VerticalEnrollmentRequest request,
        CancellationToken ct = default)
    {
        var failures = VerticalRequestValidator.Validate(request);
        if (failures.Count > 0) throw new ValidationException(failures);

        if (await db.Verticals.AnyAsync(v => v.Slug == request.Slug, ct))
            throw new SlugConflictException(request.Slug);

        var vertical = new Vertical
        {
            Id = Guid.NewGuid(),
            Slug = request.Slug,
            DisplayName = request.DisplayName,
            Description = request.Description,
            OwnerTeam = request.OwnerTeam,
            OwnerEmail = request.OwnerEmail,
            ComponentPrefix = NamingConvention.GetComponentPrefix(request.ComponentPrefix),
            LocalPort = await AllocateLocalPortAsync(ct),
            CloudConfig = new VerticalCloudConfig
            {
                Id = Guid.NewGuid(),
                Provider = request.CloudProvider.Provider,
                AwsAccountId = request.CloudProvider.AwsAccountId,
                IamRoleArn = request.CloudProvider.IamRoleArn,
                DefaultRegion = request.CloudProvider.DefaultRegion,
            },
            SourceControlConfig = new VerticalSourceControlConfig
            {
                Id = Guid.NewGuid(),
                Platform = request.SourceControl.Platform,
                // Every vertical uses the Forge organization and Forge's own token (docs/FORGE_GITHUB_STUDIO_SPEC.md,
                // G1–G3): the org is not taken from the request, and no token is stored.
                GitHubOrg = gitHubOptions?.Value.Organization ?? request.SourceControl.GitHubOrg,
                AccessToken = null,
                DefaultVisibility = "Private",
                DefaultBranchProtection = true,
            },
            TechDefaults = new EntityTechDefaults
            {
                Id = Guid.NewGuid(),
                Environments = [.. request.TechDefaults.Environments],
                DefaultEnvironment = request.TechDefaults.DefaultEnvironment,
                GenerateTerraform = request.TechDefaults.GenerateTerraform,
                GenerateCdk = request.TechDefaults.GenerateCdk,
                DefaultDbEngine = request.TechDefaults.DefaultDbEngine,
            },
        };

        db.Verticals.Add(vertical);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                await db.SaveChangesAsync(ct);
                break;
            }
            catch (DbUpdateException ex) when (IsLocalPortViolation(ex))
            {
                if (attempt == 4)
                    throw new InvalidOperationException("No local development ports remain available.");

                vertical.LocalPort = await AllocateLocalPortAsync(ct);
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex))
            {
                throw new SlugConflictException(request.Slug);
            }
        }

        return MapToResponse(vertical);
    }

    public async Task<IReadOnlyList<VerticalSummaryResponse>> ListAsync(CancellationToken ct = default)
    {
        var verticals = await db.Verticals
            .AsNoTracking()
            .Include(v => v.CloudConfig)
            .Include(v => v.SourceControlConfig)
            .Include(v => v.GenerationLogs)
            .Where(v => v.IsActive)
            .OrderBy(v => v.Slug)
            .ToListAsync(ct);

        return verticals.Select(v => new VerticalSummaryResponse
        {
            Id = v.Id,
            Slug = v.Slug,
            DisplayName = v.DisplayName,
            Description = v.Description,
            CloudProvider = v.CloudConfig?.Provider ?? "Unknown",
            SourceControl = v.SourceControlConfig?.Platform ?? "Unknown",
            ServiceCount = v.GenerationLogs.Sum(g => g.ServiceCount),
            EnrolledAt = new DateTimeOffset(v.CreatedAt, TimeSpan.Zero),
            ComponentPrefix = v.ComponentPrefix,
            LocalPort = v.LocalPort is >= 1024 and <= 65535 ? v.LocalPort : 4201,
        }).ToList();
    }

    public async Task<VerticalResponse?> GetAsync(string slug, CancellationToken ct = default)
    {
        var vertical = await db.Verticals
            .AsNoTracking()
            .Include(v => v.CloudConfig)
            .Include(v => v.SourceControlConfig)
            .Include(v => v.TechDefaults)
            .FirstOrDefaultAsync(v => v.Slug == slug && v.IsActive, ct);

        return vertical is null ? null : MapToResponse(vertical);
    }

    public async Task<VerticalResponse?> UpdateAsync(
        string slug,
        UpdateVerticalRequest request,
        CancellationToken ct = default)
    {
        var failures = VerticalRequestValidator.Validate(request);
        if (failures.Count > 0) throw new ValidationException(failures);

        var vertical = await db.Verticals
            .Include(v => v.CloudConfig)
            .Include(v => v.SourceControlConfig)
            .Include(v => v.TechDefaults)
            .FirstOrDefaultAsync(v => v.Slug == slug && v.IsActive, ct);

        if (vertical is null) return null;

        vertical.DisplayName = request.DisplayName;
        vertical.Description = request.Description;
        vertical.OwnerTeam = request.OwnerTeam;
        vertical.OwnerEmail = request.OwnerEmail;
        vertical.UpdatedAt = DateTime.UtcNow;

        if (vertical.TechDefaults is not null)
        {
            vertical.TechDefaults.Environments = [.. request.TechDefaults.Environments];
            vertical.TechDefaults.DefaultEnvironment = request.TechDefaults.DefaultEnvironment;
            vertical.TechDefaults.GenerateTerraform = request.TechDefaults.GenerateTerraform;
            vertical.TechDefaults.GenerateCdk = request.TechDefaults.GenerateCdk;
            vertical.TechDefaults.DefaultDbEngine = request.TechDefaults.DefaultDbEngine;
            vertical.TechDefaults.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(ct);

        return MapToResponse(vertical);
    }

    public async Task<bool> UnenrollAsync(string slug, CancellationToken ct = default)
    {
        var vertical = await db.Verticals
            .FirstOrDefaultAsync(v => v.Slug == slug && v.IsActive, ct);

        if (vertical is null) return false;

        vertical.IsActive = false;
        vertical.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        return true;
    }

    public static VerticalResponse MapToResponse(Vertical vertical) => new()
    {
        Id = vertical.Id,
        Slug = vertical.Slug,
        DisplayName = vertical.DisplayName,
        CloudProvider = vertical.CloudConfig?.Provider ?? "Unknown",
        SourceControl = vertical.SourceControlConfig?.Platform ?? "Unknown",
        GitHubOrg = vertical.SourceControlConfig?.GitHubOrg ?? string.Empty,
        Environments = vertical.TechDefaults?.Environments ?? [],
        EnrolledAt = new DateTimeOffset(vertical.CreatedAt, TimeSpan.Zero),
        ComponentPrefix = vertical.ComponentPrefix,
        LocalPort = vertical.LocalPort is >= 1024 and <= 65535 ? vertical.LocalPort : 4201,
    };

    private async Task<int> AllocateLocalPortAsync(CancellationToken ct)
    {
        var maximum = await db.Verticals
            .MaxAsync(v => (int?)v.LocalPort, ct) ?? 4200;

        var next = maximum + 1;
        if (next > 65535)
            throw new InvalidOperationException("No local development ports remain available.");

        return next;
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation;

    private static bool IsLocalPortViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException pg
        && pg.SqlState == PostgresErrorCodes.UniqueViolation
        && pg.ConstraintName == "idx_verticals_local_port";
}
