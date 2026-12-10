CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260101000000_AddTenants') THEN
    CREATE TABLE tenants (
        "Id" uuid NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Status" character varying(32) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_tenants" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260101000000_AddTenants') THEN
    INSERT INTO tenants ("Id", "CreatedAt", "Name", "Status", "UpdatedAt")
    VALUES ('a58cda7a-a424-4327-99b8-a9cc611972f7', TIMESTAMPTZ '2026-11-29T00:00:00+00:00', 'clv', 'Active', TIMESTAMPTZ '2026-11-29T00:00:00+00:00');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260101000000_AddTenants') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20260101000000_AddTenants', '10.0.8');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261120000000_AddWorkspaceTasks') THEN
    CREATE TABLE workspace_tasks (
        "TenantId" uuid NOT NULL,
        "Id" uuid NOT NULL,
        "OwnerSubject" character varying(128) NOT NULL,
        "Title" character varying(200) NOT NULL,
        "Description" character varying(4000),
        "IsCompleted" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone NOT NULL,
        "Version" uuid NOT NULL,
        CONSTRAINT "PK_workspace_tasks" PRIMARY KEY ("TenantId", "Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261120000000_AddWorkspaceTasks') THEN
    CREATE INDEX "IX_workspace_tasks_tenant_owner_created_id" ON workspace_tasks ("TenantId", "OwnerSubject", "CreatedAt", "Id");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261120000000_AddWorkspaceTasks') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261120000000_AddWorkspaceTasks', '10.0.8');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201000000_AddEntitlements') THEN
    CREATE TABLE entitlement_tenant_modules (
        "TenantId" uuid NOT NULL,
        "ModuleKey" character varying(100) NOT NULL,
        "Enabled" boolean NOT NULL,
        "UpdatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_entitlement_tenant_modules" PRIMARY KEY ("TenantId", "ModuleKey")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201000000_AddEntitlements') THEN
    CREATE TABLE entitlement_role_features (
        "TenantId" uuid NOT NULL,
        "RoleName" character varying(100) NOT NULL,
        "FeatureKey" character varying(150) NOT NULL,
        "Enabled" boolean NOT NULL,
        "UpdatedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_entitlement_role_features" PRIMARY KEY ("TenantId", "RoleName", "FeatureKey")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201000000_AddEntitlements') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261201000000_AddEntitlements', '10.0.8');
    END IF;
END $EF$;
COMMIT;

