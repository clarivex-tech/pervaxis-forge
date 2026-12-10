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
using Microsoft.EntityFrameworkCore.Design;

namespace Pervaxis.Forge.Api.Data;

/// <summary>
/// Used only by the EF tools (<c>dotnet ef migrations add</c> / <c>migrations script</c>), so they do not start the
/// API and read AWS secrets. Generating a script never connects to a database. The forge-deploy workflow generates an
/// idempotent script and applies it with psql.
/// </summary>
internal sealed class ForgeDbContextDesignTimeFactory : IDesignTimeDbContextFactory<ForgeDbContext>
{
    public ForgeDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("FORGE_DESIGN_CONNECTION")
            ?? "Host=localhost;Database=forge;Username=forge_admin";
        var options = new DbContextOptionsBuilder<ForgeDbContext>().UseNpgsql(connection).Options;
        return new ForgeDbContext(options);
    }
}
