using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pervaxis.Forge.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Fix_ProvisioningAuditLog_Outbox_FK : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "outbox",
                columns: table => new
                {
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AggregateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Payload = table.Column<JsonDocument>(type: "jsonb", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    PublishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PublishAttempts = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    LastPublishAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_tenant_event", x => new { x.TenantId, x.EventId });
                });

            migrationBuilder.CreateTable(
                name: "press_users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CognitoSub = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "active"),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Metadata = table.Column<Dictionary<string, object>>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_press_users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Slug = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "active"),
                    FrappeCompanyId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    FrappeSiteUrl = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Metadata = table.Column<Dictionary<string, object>>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "idempotency_keys",
                columns: table => new
                {
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    HandlerName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_idempotency_keys_event_handler", x => new { x.EventId, x.HandlerName });
                    table.ForeignKey(
                        name: "FK_idempotency_keys_outbox_TenantId_EventId",
                        columns: x => new { x.TenantId, x.EventId },
                        principalTable: "outbox",
                        principalColumns: new[] { "TenantId", "EventId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "provisioning_audit_log",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    Component = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "pending"),
                    ErrorCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ErrorMessage = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RetryCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    DurationMs = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_provisioning_audit_log", x => x.Id);
                    table.ForeignKey(
                        name: "FK_provisioning_audit_log_outbox_TenantId_EventId",
                        columns: x => new { x.TenantId, x.EventId },
                        principalTable: "outbox",
                        principalColumns: new[] { "TenantId", "EventId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "departments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_departments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_departments_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "platform_roles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Permissions = table.Column<string>(type: "jsonb", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_platform_roles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_platform_roles_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "press_groups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_press_groups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_press_groups_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "press_roles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Permissions = table.Column<string>(type: "jsonb", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_press_roles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_press_roles_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_tenant_memberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "active"),
                    JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    ActivatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Metadata = table.Column<Dictionary<string, object>>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_tenant_memberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_tenant_memberships_platform_roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "platform_roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_tenant_memberships_press_users_UserId",
                        column: x => x.UserId,
                        principalTable: "press_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_tenant_memberships_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_press_contexts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepartmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    PressRoleId = table.Column<Guid>(type: "uuid", nullable: true),
                    Metadata = table.Column<Dictionary<string, object>>(type: "jsonb", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_press_contexts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_press_contexts_departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_user_press_contexts_press_roles_PressRoleId",
                        column: x => x.PressRoleId,
                        principalTable: "press_roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_user_press_contexts_press_users_UserId",
                        column: x => x.UserId,
                        principalTable: "press_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_press_contexts_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_press_groups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    PressGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UserContextId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_press_groups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_press_groups_press_groups_PressGroupId",
                        column: x => x.PressGroupId,
                        principalTable: "press_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_press_groups_press_users_UserId",
                        column: x => x.UserId,
                        principalTable: "press_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_press_groups_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_press_groups_user_press_contexts_UserContextId",
                        column: x => x.UserContextId,
                        principalTable: "user_press_contexts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "idx_departments_deleted_at",
                table: "departments",
                column: "DeletedAt");

            migrationBuilder.CreateIndex(
                name: "idx_departments_tenant_code",
                table: "departments",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_departments_tenant_id",
                table: "departments",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "idx_departments_tenant_name",
                table: "departments",
                columns: new[] { "TenantId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_idempotency_keys_TenantId_EventId",
                table: "idempotency_keys",
                columns: new[] { "TenantId", "EventId" });

            migrationBuilder.CreateIndex(
                name: "idx_outbox_idempotency_key",
                table: "outbox",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_outbox_published_at",
                table: "outbox",
                column: "PublishedAt");

            migrationBuilder.CreateIndex(
                name: "idx_outbox_tenant_created_at",
                table: "outbox",
                columns: new[] { "TenantId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "idx_outbox_tenant_published_at",
                table: "outbox",
                columns: new[] { "TenantId", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "idx_platform_roles_tenant_id",
                table: "platform_roles",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "idx_platform_roles_tenant_name",
                table: "platform_roles",
                columns: new[] { "TenantId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_press_groups_deleted_at",
                table: "press_groups",
                column: "DeletedAt");

            migrationBuilder.CreateIndex(
                name: "idx_press_groups_tenant_code",
                table: "press_groups",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_press_groups_tenant_id",
                table: "press_groups",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "idx_press_groups_tenant_name",
                table: "press_groups",
                columns: new[] { "TenantId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_press_roles_tenant_id",
                table: "press_roles",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "idx_press_roles_tenant_name",
                table: "press_roles",
                columns: new[] { "TenantId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_press_users_cognito_sub",
                table: "press_users",
                column: "CognitoSub",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_press_users_deleted_at",
                table: "press_users",
                column: "DeletedAt");

            migrationBuilder.CreateIndex(
                name: "idx_press_users_email",
                table: "press_users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_press_users_status",
                table: "press_users",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "idx_provisioning_audit_log_component",
                table: "provisioning_audit_log",
                column: "Component");

            migrationBuilder.CreateIndex(
                name: "idx_provisioning_audit_log_event_id",
                table: "provisioning_audit_log",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "idx_provisioning_audit_log_status",
                table: "provisioning_audit_log",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "idx_provisioning_audit_log_tenant_id",
                table: "provisioning_audit_log",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "idx_provisioning_audit_log_timestamp",
                table: "provisioning_audit_log",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_provisioning_audit_log_TenantId_EventId",
                table: "provisioning_audit_log",
                columns: new[] { "TenantId", "EventId" });

            migrationBuilder.CreateIndex(
                name: "idx_tenants_deleted_at",
                table: "tenants",
                column: "DeletedAt");

            migrationBuilder.CreateIndex(
                name: "idx_tenants_slug",
                table: "tenants",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_tenants_status",
                table: "tenants",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "idx_user_press_contexts_deleted_at",
                table: "user_press_contexts",
                column: "DeletedAt");

            migrationBuilder.CreateIndex(
                name: "idx_user_press_contexts_department_id",
                table: "user_press_contexts",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "idx_user_press_contexts_role_id",
                table: "user_press_contexts",
                column: "PressRoleId");

            migrationBuilder.CreateIndex(
                name: "idx_user_press_contexts_tenant_id",
                table: "user_press_contexts",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "idx_user_press_contexts_user_tenant",
                table: "user_press_contexts",
                columns: new[] { "UserId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_user_press_groups_deleted_at",
                table: "user_press_groups",
                column: "DeletedAt");

            migrationBuilder.CreateIndex(
                name: "idx_user_press_groups_group_id",
                table: "user_press_groups",
                column: "PressGroupId");

            migrationBuilder.CreateIndex(
                name: "idx_user_press_groups_tenant_id",
                table: "user_press_groups",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "idx_user_press_groups_user_tenant_group",
                table: "user_press_groups",
                columns: new[] { "UserId", "TenantId", "PressGroupId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_press_groups_UserContextId",
                table: "user_press_groups",
                column: "UserContextId");

            migrationBuilder.CreateIndex(
                name: "idx_user_tenant_memberships_role_id",
                table: "user_tenant_memberships",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "idx_user_tenant_memberships_status",
                table: "user_tenant_memberships",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "idx_user_tenant_memberships_tenant_id",
                table: "user_tenant_memberships",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "idx_user_tenant_memberships_user_tenant",
                table: "user_tenant_memberships",
                columns: new[] { "UserId", "TenantId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "idempotency_keys");

            migrationBuilder.DropTable(
                name: "provisioning_audit_log");

            migrationBuilder.DropTable(
                name: "user_press_groups");

            migrationBuilder.DropTable(
                name: "user_tenant_memberships");

            migrationBuilder.DropTable(
                name: "outbox");

            migrationBuilder.DropTable(
                name: "press_groups");

            migrationBuilder.DropTable(
                name: "user_press_contexts");

            migrationBuilder.DropTable(
                name: "platform_roles");

            migrationBuilder.DropTable(
                name: "departments");

            migrationBuilder.DropTable(
                name: "press_roles");

            migrationBuilder.DropTable(
                name: "press_users");

            migrationBuilder.DropTable(
                name: "tenants");
        }
    }
}
