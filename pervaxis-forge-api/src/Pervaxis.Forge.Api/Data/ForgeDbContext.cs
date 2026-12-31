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
using Pervaxis.Forge.Api.Data.Entities;
using Pervaxis.Forge.Api.Data.Entities.Identity;
using Pervaxis.Forge.Api.Data.Entities.Organization;
using System.Text.Json;

namespace Pervaxis.Forge.Api.Data;

public class ForgeDbContext(
    DbContextOptions<ForgeDbContext> options) : DbContext(options)
{

    public DbSet<AgentCredential> AgentCredentials => Set<AgentCredential>();
    public DbSet<HumanApproval> HumanApprovals => Set<HumanApproval>();
    public DbSet<Vertical> Verticals => Set<Vertical>();
    public DbSet<VerticalCloudConfig> VerticalCloudConfigs => Set<VerticalCloudConfig>();
    public DbSet<VerticalSourceControlConfig> VerticalSourceControlConfigs => Set<VerticalSourceControlConfig>();
    public DbSet<VerticalTechDefaults> VerticalTechDefaults => Set<VerticalTechDefaults>();
    public DbSet<GenerationLog> GenerationLogs => Set<GenerationLog>();
    public DbSet<GeneratedService> GeneratedServices => Set<GeneratedService>();
    public DbSet<DeploymentOutput> DeploymentOutputs => Set<DeploymentOutput>();

    // Identity Foundation entities
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserTenantMembership> UserTenantMemberships => Set<UserTenantMembership>();
    public DbSet<PlatformRole> PlatformRoles => Set<PlatformRole>();
    public DbSet<Outbox> Outbox => Set<Outbox>();
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();
    public DbSet<ProvisioningAuditLog> ProvisioningAuditLogs => Set<ProvisioningAuditLog>();

    // Press Organization entities
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<PressRole> PressRoles => Set<PressRole>();
    public DbSet<PressGroup> PressGroups => Set<PressGroup>();
    public DbSet<UserPressContext> UserPressContexts => Set<UserPressContext>();
    public DbSet<UserPressGroup> UserPressGroups => Set<UserPressGroup>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── AgentCredential ──────────────────────────────────────────────────
        modelBuilder.Entity<AgentCredential>(e =>
        {
            e.ToTable("agent_credentials");
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(c => c.AgentId).HasMaxLength(255).IsRequired();
            e.Property(c => c.HashedKey).HasMaxLength(64).IsRequired();
            e.Property(c => c.Scopes).HasColumnType("text[]").IsRequired();
            e.Property(c => c.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(c => c.RevokedAt);

            e.Ignore(c => c.IsRevoked);

            e.HasIndex(c => c.AgentId).HasDatabaseName("idx_agent_credentials_agent_id");
        });

        // ── HumanApproval ────────────────────────────────────────────────────
        modelBuilder.Entity<HumanApproval>(e =>
        {
            e.ToTable("human_approvals");
            e.HasKey(a => a.Id);
            e.Property(a => a.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(a => a.AgentId).HasMaxLength(255).IsRequired();
            e.Property(a => a.Action).HasMaxLength(50).IsRequired();
            e.Property(a => a.TargetSlug).HasMaxLength(100);
            e.Property(a => a.ApprovedBy).HasMaxLength(255).IsRequired();
            e.Property(a => a.ApprovedAt).HasDefaultValueSql("NOW()");
            e.Property(a => a.ExpiresAt);
            e.Property(a => a.RevokedAt);

            e.HasIndex(a => new { a.AgentId, a.Action }).HasDatabaseName("idx_human_approvals_agent_action");
        });

        // ── Vertical ─────────────────────────────────────────────────────────
        modelBuilder.Entity<Vertical>(e =>
        {
            e.ToTable("verticals");
            e.HasKey(v => v.Id);
            e.Property(v => v.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(v => v.Slug).HasMaxLength(100).IsRequired();
            e.Property(v => v.DisplayName).HasMaxLength(255).IsRequired();
            e.Property(v => v.OwnerTeam).HasMaxLength(255).IsRequired();
            e.Property(v => v.OwnerEmail).HasMaxLength(255).IsRequired();
            e.Property(v => v.ComponentPrefix).HasMaxLength(5).IsRequired();
            e.Property(v => v.LocalPort).HasDefaultValue(4201).IsRequired();
            e.Property(v => v.IsActive).HasDefaultValue(true);
            e.Property(v => v.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(v => v.UpdatedAt).HasDefaultValueSql("NOW()");

            e.HasIndex(v => v.Slug).IsUnique().HasDatabaseName("idx_verticals_slug");
            e.HasIndex(v => v.LocalPort).IsUnique().HasDatabaseName("idx_verticals_local_port");

            e.HasOne(v => v.CloudConfig)
                .WithOne(c => c.Vertical)
                .HasForeignKey<VerticalCloudConfig>(c => c.VerticalId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(v => v.SourceControlConfig)
                .WithOne(c => c.Vertical)
                .HasForeignKey<VerticalSourceControlConfig>(c => c.VerticalId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(v => v.TechDefaults)
                .WithOne(t => t.Vertical)
                .HasForeignKey<VerticalTechDefaults>(t => t.VerticalId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasMany(v => v.GenerationLogs)
                .WithOne(g => g.Vertical)
                .HasForeignKey(g => g.VerticalId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasMany(v => v.GeneratedServices)
                .WithOne(s => s.Vertical)
                .HasForeignKey(s => s.VerticalId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── VerticalCloudConfig ───────────────────────────────────────────────
        modelBuilder.Entity<VerticalCloudConfig>(e =>
        {
            e.ToTable("vertical_cloud_configs");
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(c => c.Provider).HasMaxLength(50).HasDefaultValue("AWS").IsRequired();
            e.Property(c => c.AwsAccountId).HasMaxLength(12);
            e.Property(c => c.DefaultRegion).HasMaxLength(50).HasDefaultValue("us-east-1").IsRequired();
            e.Property(c => c.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(c => c.UpdatedAt).HasDefaultValueSql("NOW()");

            e.HasIndex(c => new { c.VerticalId, c.Provider }).IsUnique();

            e.Property(c => c.IamRoleArn);
        });

        // ── VerticalSourceControlConfig ───────────────────────────────────────
        modelBuilder.Entity<VerticalSourceControlConfig>(e =>
        {
            e.ToTable("vertical_source_control_configs");
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(c => c.Platform).HasMaxLength(50).HasDefaultValue("GitHub").IsRequired();
            e.Property(c => c.GitHubOrg).HasMaxLength(255);
            e.Property(c => c.DefaultVisibility).HasMaxLength(20).HasDefaultValue("Private").IsRequired();
            e.Property(c => c.DefaultBranchProtection).HasDefaultValue(true);
            e.Property(c => c.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(c => c.UpdatedAt).HasDefaultValueSql("NOW()");

            e.HasIndex(c => new { c.VerticalId, c.Platform }).IsUnique();

            e.Property(c => c.AccessToken);
        });

        // ── VerticalTechDefaults ──────────────────────────────────────────────
        modelBuilder.Entity<VerticalTechDefaults>(e =>
        {
            e.ToTable("vertical_tech_defaults");
            e.HasKey(t => t.Id);
            e.Property(t => t.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(t => t.Environments).HasColumnType("text[]").IsRequired();
            e.Property(t => t.DefaultEnvironment).HasMaxLength(50).HasDefaultValue("test").IsRequired();
            e.Property(t => t.GenerateTerraform).HasDefaultValue(true);
            e.Property(t => t.GenerateCdk).HasDefaultValue(true);
            e.Property(t => t.DefaultDbEngine).HasMaxLength(50);
            e.Property(t => t.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(t => t.UpdatedAt).HasDefaultValueSql("NOW()");

            e.HasIndex(t => t.VerticalId).IsUnique();
        });

        // ── GenerationLog ─────────────────────────────────────────────────────
        modelBuilder.Entity<GenerationLog>(e =>
        {
            e.ToTable("generation_logs");
            e.HasKey(g => g.Id);
            e.Property(g => g.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(g => g.Manifest)
                .HasColumnType("jsonb")
                .IsRequired()
                .HasConversion(
                    new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<JsonDocument, string>(
                        v => v.RootElement.GetRawText(),
                        v => JsonDocument.Parse(v)));
            e.Property(g => g.InfrastructureDeployed).HasDefaultValue(false);
            e.Property(g => g.GitHubReposCreated).HasDefaultValue(false);
            e.Property(g => g.CreatedBy).HasMaxLength(255).IsRequired();
            e.Property(g => g.CreatedAt).HasDefaultValueSql("NOW()");

            e.HasIndex(g => g.VerticalId).HasDatabaseName("idx_generation_logs_vertical");
            e.HasIndex(g => g.CreatedAt).IsDescending().HasDatabaseName("idx_generation_logs_created_at");

            e.HasMany(g => g.DeploymentOutputs)
                .WithOne(d => d.GenerationLog)
                .HasForeignKey(d => d.GenerationLogId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── DeploymentOutput ──────────────────────────────────────────────────
        modelBuilder.Entity<DeploymentOutput>(e =>
        {
            e.ToTable("deployment_outputs");
            e.HasKey(d => d.Id);
            e.Property(d => d.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(d => d.ServiceName).HasMaxLength(255).IsRequired();
            e.Property(d => d.ResourceType).HasMaxLength(100).IsRequired();
            e.Property(d => d.ResourceName).HasMaxLength(500).IsRequired();
            e.Property(d => d.CreatedAt).HasDefaultValueSql("NOW()");

            e.HasIndex(d => d.GenerationLogId).HasDatabaseName("idx_deployment_outputs_generation");
        });

        // ── GeneratedService ─────────────────────────────────────────────────
        modelBuilder.Entity<GeneratedService>(e =>
        {
            e.ToTable("generated_services");
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(s => s.ServiceName).HasMaxLength(255).IsRequired();
            e.Property(s => s.ServiceType).HasMaxLength(50).IsRequired();
            e.Property(s => s.ManifestJson)
                .HasColumnType("jsonb")
                .IsRequired()
                .HasConversion(
                    new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<JsonDocument, string>(
                        v => v.RootElement.GetRawText(),
                        v => JsonDocument.Parse(v)));
            e.Property(s => s.CloudProvider).HasMaxLength(50).IsRequired();
            e.Property(s => s.GeneratedAt).HasDefaultValueSql("NOW()");
            e.Property(s => s.GeneratedBy).HasMaxLength(255).IsRequired();
            e.Property(s => s.RepositoryName).HasMaxLength(100);
            e.Property(s => s.RepositoryUrl).HasMaxLength(500);
            e.Property(s => s.DefaultBranch).HasMaxLength(100);
            e.Property(s => s.BranchProtection).HasMaxLength(20);

            e.HasIndex(s => new { s.VerticalId, s.ServiceName }).IsUnique().HasDatabaseName("idx_generated_services_vertical_name");
            e.HasIndex(s => new { s.VerticalId, s.GeneratedAt }).HasDatabaseName("idx_generated_services_vertical_generated_at");
        });

        // ── Identity Foundation Entities ──────────────────────────────────────

        // ── Tenant ────────────────────────────────────────────────────────────
        modelBuilder.Entity<Tenant>(e =>
        {
            e.ToTable("tenants");
            e.HasKey(t => t.Id);
            e.Property(t => t.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(t => t.Slug).HasMaxLength(50).IsRequired();
            e.Property(t => t.Name).HasMaxLength(255).IsRequired();
            e.Property(t => t.Status).HasMaxLength(20).HasDefaultValue("active").IsRequired();
            e.Property(t => t.FrappeCompanyId).HasMaxLength(100);
            e.Property(t => t.FrappeSiteUrl).HasMaxLength(255);
            e.Property(t => t.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(t => t.UpdatedAt).HasDefaultValueSql("NOW()");
            e.Property(t => t.DeletedAt);
            e.Property(t => t.Metadata)
                .HasColumnType("jsonb")
                .HasConversion(
                    new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<Dictionary<string, object>?, string?>(
                        v => v == null ? null : System.Text.Json.JsonSerializer.Serialize(v),
                        v => v == null ? null : System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v)));

            e.HasIndex(t => t.Slug).IsUnique().HasDatabaseName("idx_tenants_slug");
            e.HasIndex(t => t.Status).HasDatabaseName("idx_tenants_status");
            e.HasIndex(t => t.DeletedAt).HasDatabaseName("idx_tenants_deleted_at");

            // Soft delete filter: exclude deleted tenants from normal queries
            e.HasQueryFilter(t => t.DeletedAt == null);

            e.HasMany(t => t.Memberships)
                .WithOne(m => m.Tenant)
                .HasForeignKey(m => m.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasMany(t => t.Roles)
                .WithOne(r => r.Tenant)
                .HasForeignKey(r => r.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── User ──────────────────────────────────────────────────────────────
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("press_users");
            e.HasKey(u => u.Id);
            e.Property(u => u.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(u => u.Email).HasMaxLength(255).IsRequired();
            e.Property(u => u.FirstName).HasMaxLength(100);
            e.Property(u => u.LastName).HasMaxLength(100);
            e.Property(u => u.CognitoSub).HasMaxLength(36).IsRequired();
            e.Property(u => u.Status).HasMaxLength(20).HasDefaultValue("active").IsRequired();
            e.Property(u => u.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(u => u.UpdatedAt).HasDefaultValueSql("NOW()");
            e.Property(u => u.DeletedAt);
            e.Property(u => u.Metadata)
                .HasColumnType("jsonb")
                .HasConversion(
                    new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<Dictionary<string, object>?, string?>(
                        v => v == null ? null : System.Text.Json.JsonSerializer.Serialize(v),
                        v => v == null ? null : System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v)));

            e.HasIndex(u => u.Email).IsUnique().HasDatabaseName("idx_press_users_email");
            e.HasIndex(u => u.CognitoSub).IsUnique().HasDatabaseName("idx_press_users_cognito_sub");
            e.HasIndex(u => u.Status).HasDatabaseName("idx_press_users_status");
            e.HasIndex(u => u.DeletedAt).HasDatabaseName("idx_press_users_deleted_at");

            // Soft delete filter: exclude deleted users from normal queries
            e.HasQueryFilter(u => u.DeletedAt == null);

            e.HasMany(u => u.Memberships)
                .WithOne(m => m.User)
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── PlatformRole ─────────────────────────────────────────────────────
        modelBuilder.Entity<PlatformRole>(e =>
        {
            e.ToTable("platform_roles");
            e.HasKey(r => r.Id);
            e.Property(r => r.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(r => r.Name).HasMaxLength(50).IsRequired();
            e.Property(r => r.Permissions)
                .HasColumnType("jsonb")
                .HasConversion(
                    new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<List<string>?, string?>(
                        v => v == null ? null : System.Text.Json.JsonSerializer.Serialize(v),
                        v => v == null ? null : System.Text.Json.JsonSerializer.Deserialize<List<string>>(v)));
            e.Property(r => r.CreatedAt).HasDefaultValueSql("NOW()");

            e.HasIndex(r => r.TenantId).HasDatabaseName("idx_platform_roles_tenant_id");
            e.HasIndex(r => new { r.TenantId, r.Name }).IsUnique().HasDatabaseName("idx_platform_roles_tenant_name");

            e.HasOne(r => r.Tenant)
                .WithMany(t => t.Roles)
                .HasForeignKey(r => r.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasMany(r => r.Memberships)
                .WithOne(m => m.Role)
                .HasForeignKey(m => m.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ── UserTenantMembership ──────────────────────────────────────────────
        modelBuilder.Entity<UserTenantMembership>(e =>
        {
            e.ToTable("user_tenant_memberships");
            e.HasKey(m => m.Id);
            e.Property(m => m.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(m => m.Status).HasMaxLength(20).HasDefaultValue("active").IsRequired();
            e.Property(m => m.JoinedAt).HasDefaultValueSql("NOW()");
            e.Property(m => m.ActivatedBy).HasMaxLength(255);
            e.Property(m => m.Metadata)
                .HasColumnType("jsonb")
                .HasConversion(
                    new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<Dictionary<string, object>?, string?>(
                        v => v == null ? null : System.Text.Json.JsonSerializer.Serialize(v),
                        v => v == null ? null : System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v)));

            e.HasIndex(m => new { m.UserId, m.TenantId }).IsUnique().HasDatabaseName("idx_user_tenant_memberships_user_tenant");
            e.HasIndex(m => m.TenantId).HasDatabaseName("idx_user_tenant_memberships_tenant_id");
            e.HasIndex(m => m.RoleId).HasDatabaseName("idx_user_tenant_memberships_role_id");
            e.HasIndex(m => m.Status).HasDatabaseName("idx_user_tenant_memberships_status");

            e.HasOne(m => m.User)
                .WithMany(u => u.Memberships)
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(m => m.Tenant)
                .WithMany(t => t.Memberships)
                .HasForeignKey(m => m.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(m => m.Role)
                .WithMany(r => r.Memberships)
                .HasForeignKey(m => m.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Outbox ───────────────────────────────────────────────────────────
        modelBuilder.Entity<Outbox>(e =>
        {
            e.ToTable("outbox");
            e.HasKey(o => new { o.TenantId, o.EventId }).HasName("pk_outbox_tenant_event");
            e.Property(o => o.EventType).HasMaxLength(100).IsRequired();
            e.Property(o => o.IdempotencyKey).HasMaxLength(100).IsRequired();
            e.Property(o => o.Payload)
                .HasColumnType("jsonb")
                .HasConversion(
                    new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<JsonDocument?, string?>(
                        v => v == null ? null : v.RootElement.GetRawText(),
                        v => v == null ? null : JsonDocument.Parse(v)));
            e.Property(o => o.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(o => o.PublishAttempts).HasDefaultValue(0);

            e.HasIndex(o => o.PublishedAt).HasDatabaseName("idx_outbox_published_at");
            e.HasIndex(o => new { o.TenantId, o.PublishedAt }).HasDatabaseName("idx_outbox_tenant_published_at");
            e.HasIndex(o => new { o.TenantId, o.CreatedAt }).HasDatabaseName("idx_outbox_tenant_created_at");
            e.HasIndex(o => o.IdempotencyKey).IsUnique().HasDatabaseName("idx_outbox_idempotency_key");

            // Soft delete filter: exclude published events from polling (optimization)
            e.HasQueryFilter(o => o.PublishedAt == null);
        });

        // ── IdempotencyKey ────────────────────────────────────────────────────
        modelBuilder.Entity<IdempotencyKey>(e =>
        {
            e.ToTable("idempotency_keys");
            e.HasKey(k => new { k.EventId, k.HandlerName }).HasName("pk_idempotency_keys_event_handler");
            e.Property(k => k.HandlerName).HasMaxLength(255).IsRequired();
            e.Property(k => k.ProcessedAt).HasDefaultValueSql("NOW()");

            e.HasOne(k => k.Outbox)
                .WithMany()
                .HasForeignKey(k => new { k.TenantId, k.EventId })
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── ProvisioningAuditLog ──────────────────────────────────────────────
        modelBuilder.Entity<ProvisioningAuditLog>(e =>
        {
            e.ToTable("provisioning_audit_log");
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(p => p.Component).HasMaxLength(50).IsRequired();
            e.Property(p => p.Status).HasMaxLength(20).HasDefaultValue("pending").IsRequired();
            e.Property(p => p.ErrorCode).HasMaxLength(100);
            e.Property(p => p.ErrorMessage).HasMaxLength(1000);
            e.Property(p => p.RetryCount).HasDefaultValue(0);
            e.Property(p => p.Timestamp).HasDefaultValueSql("NOW()");

            e.HasIndex(p => p.EventId).HasDatabaseName("idx_provisioning_audit_log_event_id");
            e.HasIndex(p => p.TenantId).HasDatabaseName("idx_provisioning_audit_log_tenant_id");
            e.HasIndex(p => p.Component).HasDatabaseName("idx_provisioning_audit_log_component");
            e.HasIndex(p => p.Status).HasDatabaseName("idx_provisioning_audit_log_status");
            e.HasIndex(p => p.Timestamp).HasDatabaseName("idx_provisioning_audit_log_timestamp");

            e.HasOne(p => p.Outbox)
                .WithMany()
                .HasForeignKey(p => new { p.TenantId, p.EventId })
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── Organization Entities ────────────────────────────────────────────

        // ── Department ───────────────────────────────────────────────────────
        modelBuilder.Entity<Department>(e =>
        {
            e.ToTable("departments");
            e.HasKey(d => d.Id);
            e.Property(d => d.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(d => d.Name).HasMaxLength(100).IsRequired();
            e.Property(d => d.Code).HasMaxLength(50).IsRequired();
            e.Property(d => d.IsActive).HasDefaultValue(true);
            e.Property(d => d.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(d => d.UpdatedAt).HasDefaultValueSql("NOW()");
            e.Property(d => d.DeletedAt);

            e.HasIndex(d => new { d.TenantId, d.Name }).IsUnique().HasDatabaseName("idx_departments_tenant_name");
            e.HasIndex(d => new { d.TenantId, d.Code }).IsUnique().HasDatabaseName("idx_departments_tenant_code");
            e.HasIndex(d => d.TenantId).HasDatabaseName("idx_departments_tenant_id");
            e.HasIndex(d => d.DeletedAt).HasDatabaseName("idx_departments_deleted_at");

            // Soft delete filter
            e.HasQueryFilter(d => d.DeletedAt == null);

            e.HasOne(d => d.Tenant)
                .WithMany(t => t.Departments)
                .HasForeignKey(d => d.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── PressRole ────────────────────────────────────────────────────────
        modelBuilder.Entity<PressRole>(e =>
        {
            e.ToTable("press_roles");
            e.HasKey(r => r.Id);
            e.Property(r => r.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(r => r.Name).HasMaxLength(100).IsRequired();
            e.Property(r => r.Permissions)
                .HasColumnType("jsonb")
                .HasConversion(
                    new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<List<string>?, string?>(
                        v => v == null ? null : System.Text.Json.JsonSerializer.Serialize(v),
                        v => v == null ? null : System.Text.Json.JsonSerializer.Deserialize<List<string>>(v)));
            e.Property(r => r.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(r => r.UpdatedAt).HasDefaultValueSql("NOW()");

            e.HasIndex(r => new { r.TenantId, r.Name }).IsUnique().HasDatabaseName("idx_press_roles_tenant_name");
            e.HasIndex(r => r.TenantId).HasDatabaseName("idx_press_roles_tenant_id");

            e.HasOne(r => r.Tenant)
                .WithMany(t => t.PressRoles)
                .HasForeignKey(r => r.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── PressGroup ───────────────────────────────────────────────────────
        modelBuilder.Entity<PressGroup>(e =>
        {
            e.ToTable("press_groups");
            e.HasKey(g => g.Id);
            e.Property(g => g.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(g => g.Name).HasMaxLength(100).IsRequired();
            e.Property(g => g.Code).HasMaxLength(50).IsRequired();
            e.Property(g => g.IsActive).HasDefaultValue(true);
            e.Property(g => g.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(g => g.UpdatedAt).HasDefaultValueSql("NOW()");
            e.Property(g => g.DeletedAt);

            e.HasIndex(g => new { g.TenantId, g.Name }).IsUnique().HasDatabaseName("idx_press_groups_tenant_name");
            e.HasIndex(g => new { g.TenantId, g.Code }).IsUnique().HasDatabaseName("idx_press_groups_tenant_code");
            e.HasIndex(g => g.TenantId).HasDatabaseName("idx_press_groups_tenant_id");
            e.HasIndex(g => g.DeletedAt).HasDatabaseName("idx_press_groups_deleted_at");

            // Soft delete filter
            e.HasQueryFilter(g => g.DeletedAt == null);

            e.HasOne(g => g.Tenant)
                .WithMany(t => t.PressGroups)
                .HasForeignKey(g => g.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ── UserPressContext ──────────────────────────────────────────────────
        modelBuilder.Entity<UserPressContext>(e =>
        {
            e.ToTable("user_press_contexts");
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(c => c.Metadata)
                .HasColumnType("jsonb")
                .HasConversion(
                    new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<Dictionary<string, object>?, string?>(
                        v => v == null ? null : System.Text.Json.JsonSerializer.Serialize(v),
                        v => v == null ? null : System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v)));
            e.Property(c => c.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(c => c.UpdatedAt).HasDefaultValueSql("NOW()");
            e.Property(c => c.DeletedAt);

            e.HasIndex(c => new { c.UserId, c.TenantId }).IsUnique().HasDatabaseName("idx_user_press_contexts_user_tenant");
            e.HasIndex(c => c.TenantId).HasDatabaseName("idx_user_press_contexts_tenant_id");
            e.HasIndex(c => c.DepartmentId).HasDatabaseName("idx_user_press_contexts_department_id");
            e.HasIndex(c => c.PressRoleId).HasDatabaseName("idx_user_press_contexts_role_id");
            e.HasIndex(c => c.DeletedAt).HasDatabaseName("idx_user_press_contexts_deleted_at");

            // Soft delete filter
            e.HasQueryFilter(c => c.DeletedAt == null);

            e.HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(c => c.Tenant)
                .WithMany(t => t.UserContexts)
                .HasForeignKey(c => c.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(c => c.Department)
                .WithMany(d => d.Users)
                .HasForeignKey(c => c.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(c => c.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(c => c.PressRoleId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // ── UserPressGroup ────────────────────────────────────────────────────
        modelBuilder.Entity<UserPressGroup>(e =>
        {
            e.ToTable("user_press_groups");
            e.HasKey(m => m.Id);
            e.Property(m => m.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(m => m.JoinedAt).HasDefaultValueSql("NOW()");
            e.Property(m => m.DeletedAt);

            e.HasIndex(m => new { m.UserId, m.TenantId, m.PressGroupId }).IsUnique().HasDatabaseName("idx_user_press_groups_user_tenant_group");
            e.HasIndex(m => m.TenantId).HasDatabaseName("idx_user_press_groups_tenant_id");
            e.HasIndex(m => m.PressGroupId).HasDatabaseName("idx_user_press_groups_group_id");
            e.HasIndex(m => m.DeletedAt).HasDatabaseName("idx_user_press_groups_deleted_at");

            // Soft delete filter
            e.HasQueryFilter(m => m.DeletedAt == null);

            e.HasOne(m => m.User)
                .WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(m => m.Tenant)
                .WithMany(t => t.UserGroups)
                .HasForeignKey(m => m.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(m => m.Group)
                .WithMany(g => g.Members)
                .HasForeignKey(m => m.PressGroupId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
