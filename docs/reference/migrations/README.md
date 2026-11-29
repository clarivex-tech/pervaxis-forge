# Reference migration scripts

`entitlements-AddEntitlements.sql` is the idempotent migration for the entitlement tables (`entitlement_tenant_modules`, `entitlement_role_features`), generated from a REST print with the entitlements module. It also creates the tenants and workspace-task tables guarded by the migration history, so it is safe to run on a database that already has them.

Review before applying. Apply with `psql` against the target database, using the password from Secrets Manager.
