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
using System.Reflection;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Pervaxis.Forge.Api.Data;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Infrastructure;

/// <summary>
/// A migration that EF cannot find is silently left out of the deploy script, and the API then fails on the missing
/// column (issue #368). Hand-written migrations without a Designer file need both attributes.
/// </summary>
public sealed class MigrationRegistrationTests
{
    private static readonly Type[] MigrationTypes = typeof(ForgeDbContext).Assembly.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsSubclassOf(typeof(Migration)))
        .ToArray();

    private static ForgeDbContext CreateContext() => new(new DbContextOptionsBuilder<ForgeDbContext>()
        .UseNpgsql("Host=localhost;Database=forge;Username=forge")
        .Options);

    [Fact]
    public void Every_migration_class_is_registered_for_the_Forge_context()
    {
        MigrationTypes.Should().NotBeEmpty();
        foreach (var type in MigrationTypes)
        {
            type.GetCustomAttribute<MigrationAttribute>().Should().NotBeNull($"{type.Name} needs [Migration(\"<id>\")]");
            type.GetCustomAttribute<DbContextAttribute>()?.ContextType.Should().Be(typeof(ForgeDbContext),
                $"{type.Name} needs [DbContext(typeof(ForgeDbContext))]");
            type.GetCustomAttribute<DbContextAttribute>().Should().NotBeNull($"{type.Name} needs [DbContext(typeof(ForgeDbContext))]");
        }
    }

    [Fact]
    public void EF_finds_every_migration_class()
    {
        using var db = CreateContext();

        db.Database.GetMigrations().Should().HaveCount(MigrationTypes.Length);
        db.Database.GetMigrations().Should().Contain("20261217191000_AddVerticalLocalPort");
    }

    // The idempotent deploy script guards by migration ID, not by table existence, so a migration scaffolded against a
    // stale snapshot re-creates existing tables and fails the deploy (issue #490).
    [Fact]
    public void No_two_migrations_create_the_same_table()
    {
        using var db = CreateContext();
        var migrations = db.GetService<IMigrationsAssembly>();

        var creators = migrations.Migrations
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .SelectMany(pair => migrations.CreateMigration(pair.Value, db.Database.ProviderName!).UpOperations
                .OfType<CreateTableOperation>()
                .Select(operation => (Table: operation.Name, Migration: pair.Key)))
            .ToList();

        creators.Should().NotBeEmpty();
        creators.GroupBy(creator => creator.Table)
            .Where(group => group.Count() > 1)
            .Select(group => $"{group.Key}: {string.Join(", ", group.Select(creator => creator.Migration))}")
            .Should().BeEmpty();
    }
}
