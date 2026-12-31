using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pervaxis.Forge.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_press_groups");

            migrationBuilder.DropTable(
                name: "press_groups");

            migrationBuilder.DropTable(
                name: "user_press_contexts");

            migrationBuilder.DropTable(
                name: "departments");

            migrationBuilder.DropTable(
                name: "press_roles");
        }
    }
}
