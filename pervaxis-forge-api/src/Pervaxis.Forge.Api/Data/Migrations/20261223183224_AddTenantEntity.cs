using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pervaxis.Forge.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Use raw SQL with IF NOT EXISTS for true idempotency
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS ""outbox"" (
    ""EventId"" uuid NOT NULL,
    ""TenantId"" uuid NOT NULL,
    ""EventType"" character varying(100) NOT NULL,
    ""AggregateId"" uuid NOT NULL,
    ""Payload"" jsonb NOT NULL,
    ""IdempotencyKey"" character varying(100) NOT NULL,
    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT (NOW()),
    ""PublishedAt"" timestamp with time zone,
    ""PublishAttempts"" integer NOT NULL DEFAULT 0,
    ""LastPublishAttemptAt"" timestamp with time zone,
    CONSTRAINT pk_outbox_tenant_event PRIMARY KEY (""TenantId"", ""EventId"")
);
");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS ""press_users"" (
    ""Id"" uuid NOT NULL DEFAULT (gen_random_uuid()),
    ""Email"" character varying(255) NOT NULL,
    ""FirstName"" character varying(100),
    ""LastName"" character varying(100),
    ""CognitoSub"" character varying(36) NOT NULL,
    ""Status"" character varying(20) NOT NULL DEFAULT 'active',
    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT (NOW()),
    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT (NOW()),
    ""DeletedAt"" timestamp with time zone,
    ""Metadata"" jsonb,
    CONSTRAINT ""PK_press_users"" PRIMARY KEY (""Id"")
);
");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS ""tenants"" (
    ""Id"" uuid NOT NULL DEFAULT (gen_random_uuid()),
    ""Slug"" character varying(50) NOT NULL,
    ""Name"" character varying(255) NOT NULL,
    ""Status"" character varying(20) NOT NULL DEFAULT 'active',
    ""FrappeCompanyId"" character varying(100),
    ""FrappeSiteUrl"" character varying(255),
    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT (NOW()),
    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT (NOW()),
    ""DeletedAt"" timestamp with time zone,
    ""Metadata"" jsonb,
    CONSTRAINT ""PK_tenants"" PRIMARY KEY (""Id"")
);
");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS ""idempotency_keys"" (
    ""EventId"" uuid NOT NULL,
    ""HandlerName"" character varying(255) NOT NULL,
    ""TenantId"" uuid NOT NULL,
    ""ProcessedAt"" timestamp with time zone NOT NULL DEFAULT (NOW()),
    CONSTRAINT pk_idempotency_keys_event_handler PRIMARY KEY (""EventId"", ""HandlerName""),
    CONSTRAINT ""FK_idempotency_keys_outbox_TenantId_EventId"" FOREIGN KEY (""TenantId"", ""EventId"") REFERENCES ""outbox""(""TenantId"", ""EventId"") ON DELETE CASCADE
);
");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS ""provisioning_audit_log"" (
    ""Id"" uuid NOT NULL DEFAULT (gen_random_uuid()),
    ""TenantId"" uuid NOT NULL,
    ""EventId"" uuid NOT NULL,
    ""Component"" character varying(50) NOT NULL,
    ""Status"" character varying(20) NOT NULL DEFAULT 'pending',
    ""ErrorCode"" character varying(100),
    ""ErrorMessage"" character varying(1000),
    ""RetryCount"" integer NOT NULL DEFAULT 0,
    ""Timestamp"" timestamp with time zone NOT NULL DEFAULT (NOW()),
    ""DurationMs"" integer,
    CONSTRAINT ""PK_provisioning_audit_log"" PRIMARY KEY (""Id""),
    CONSTRAINT ""FK_provisioning_audit_log_outbox_TenantId_EventId"" FOREIGN KEY (""TenantId"", ""EventId"") REFERENCES ""outbox""(""TenantId"", ""EventId"") ON DELETE CASCADE
);
");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS ""platform_roles"" (
    ""Id"" uuid NOT NULL DEFAULT (gen_random_uuid()),
    ""Name"" character varying(50) NOT NULL,
    ""TenantId"" uuid,
    ""Permissions"" jsonb,
    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT (NOW()),
    CONSTRAINT ""PK_platform_roles"" PRIMARY KEY (""Id""),
    CONSTRAINT ""FK_platform_roles_tenants_TenantId"" FOREIGN KEY (""TenantId"") REFERENCES ""tenants""(""Id"") ON DELETE CASCADE
);
");

            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS ""user_tenant_memberships"" (
    ""Id"" uuid NOT NULL DEFAULT (gen_random_uuid()),
    ""UserId"" uuid NOT NULL,
    ""TenantId"" uuid NOT NULL,
    ""RoleId"" uuid NOT NULL,
    ""Status"" character varying(20) NOT NULL DEFAULT 'active',
    ""JoinedAt"" timestamp with time zone NOT NULL DEFAULT (NOW()),
    ""ActivatedBy"" character varying(255),
    ""Metadata"" jsonb,
    CONSTRAINT ""PK_user_tenant_memberships"" PRIMARY KEY (""Id""),
    CONSTRAINT ""FK_user_tenant_memberships_platform_roles_RoleId"" FOREIGN KEY (""RoleId"") REFERENCES ""platform_roles""(""Id"") ON DELETE RESTRICT,
    CONSTRAINT ""FK_user_tenant_memberships_press_users_UserId"" FOREIGN KEY (""UserId"") REFERENCES ""press_users""(""Id"") ON DELETE CASCADE,
    CONSTRAINT ""FK_user_tenant_memberships_tenants_TenantId"" FOREIGN KEY (""TenantId"") REFERENCES ""tenants""(""Id"") ON DELETE CASCADE
);
");

            // Create indexes
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""IX_idempotency_keys_TenantId_EventId"" ON ""idempotency_keys""(""TenantId"", ""EventId"");");
            migrationBuilder.Sql(@"CREATE UNIQUE INDEX IF NOT EXISTS ""idx_outbox_idempotency_key"" ON ""outbox""(""IdempotencyKey"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_outbox_published_at"" ON ""outbox""(""PublishedAt"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_outbox_tenant_created_at"" ON ""outbox""(""TenantId"", ""CreatedAt"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_outbox_tenant_published_at"" ON ""outbox""(""TenantId"", ""PublishedAt"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_platform_roles_tenant_id"" ON ""platform_roles""(""TenantId"");");
            migrationBuilder.Sql(@"CREATE UNIQUE INDEX IF NOT EXISTS ""idx_platform_roles_tenant_name"" ON ""platform_roles""(""TenantId"", ""Name"");");
            migrationBuilder.Sql(@"CREATE UNIQUE INDEX IF NOT EXISTS ""idx_press_users_cognito_sub"" ON ""press_users""(""CognitoSub"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_press_users_deleted_at"" ON ""press_users""(""DeletedAt"");");
            migrationBuilder.Sql(@"CREATE UNIQUE INDEX IF NOT EXISTS ""idx_press_users_email"" ON ""press_users""(""Email"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_press_users_status"" ON ""press_users""(""Status"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_provisioning_audit_log_component"" ON ""provisioning_audit_log""(""Component"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_provisioning_audit_log_event_id"" ON ""provisioning_audit_log""(""EventId"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_provisioning_audit_log_status"" ON ""provisioning_audit_log""(""Status"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_provisioning_audit_log_tenant_id"" ON ""provisioning_audit_log""(""TenantId"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_provisioning_audit_log_timestamp"" ON ""provisioning_audit_log""(""Timestamp"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""IX_provisioning_audit_log_TenantId_EventId"" ON ""provisioning_audit_log""(""TenantId"", ""EventId"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_tenants_deleted_at"" ON ""tenants""(""DeletedAt"");");
            migrationBuilder.Sql(@"CREATE UNIQUE INDEX IF NOT EXISTS ""idx_tenants_slug"" ON ""tenants""(""Slug"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_tenants_status"" ON ""tenants""(""Status"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_user_tenant_memberships_role_id"" ON ""user_tenant_memberships""(""RoleId"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_user_tenant_memberships_status"" ON ""user_tenant_memberships""(""Status"");");
            migrationBuilder.Sql(@"CREATE INDEX IF NOT EXISTS ""idx_user_tenant_memberships_tenant_id"" ON ""user_tenant_memberships""(""TenantId"");");
            migrationBuilder.Sql(@"CREATE UNIQUE INDEX IF NOT EXISTS ""idx_user_tenant_memberships_user_tenant"" ON ""user_tenant_memberships""(""UserId"", ""TenantId"");");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "idempotency_keys");
            migrationBuilder.DropTable(name: "provisioning_audit_log");
            migrationBuilder.DropTable(name: "user_tenant_memberships");
            migrationBuilder.DropTable(name: "outbox");
            migrationBuilder.DropTable(name: "platform_roles");
            migrationBuilder.DropTable(name: "press_users");
            migrationBuilder.DropTable(name: "tenants");
        }
    }
}
