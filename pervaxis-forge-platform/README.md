# Forge platform

CDK app for the AWS account that runs Forge itself: account `024711275595` (Forge), region `us-east-1`.
Plan and decisions: [docs/FORGE_PLATFORM_ACCOUNT_PLAN.md](../docs/FORGE_PLATFORM_ACCOUNT_PLAN.md).

| Stack | Contents |
|---|---|
| `PervaxisForge-Data` | VPC (public subnets, no NAT), PostgreSQL `pervaxis-forge-db` (db.t4g.micro, no backups, deletion protection, TLS required, RDS-managed rotated password) |
| `PervaxisForge-Ui` | Launchpad bucket and CloudFront distribution |
| `PervaxisForge-Identity` | Cognito user pool `pervaxis-forge-users` (no self sign-up, MFA required with an authenticator app, threat protection), group `forge-admins`, hosted login, Launchpad app client (public, PKCE) |
| `PervaxisForge-Api` | Lambda `pervaxis-forge-api` (.NET 10, outside a VPC), HTTP API, API key and Press Infra token secrets. People sign in with Cognito; the API key is for agents and automation only |
| `PervaxisForge-Access` | GitHub OIDC provider and deploy role `pervaxis-forge-deploy` (GitHub environment `forge-platform`) |

Sizes live in `lib/config.ts`. Change them there, never in the console.

```powershell
npm ci
npm test                                                   # tests and cdk-nag checks
npx cdk diff   --all --profile pervaxis-forge              # preview
npx cdk deploy --all --profile pervaxis-forge              # asks before IAM and security changes
```

After the first deploy, put the Press Infra GitHub token into `pervaxis-forge/press-infra-github-token` with the AWS
CLI (never in code). The API Lambda starts with placeholder code; the forge-deploy workflow uploads the real build.

## Launchpad access (#441)

The Launchpad signs people in with Cognito and calls the API with their access token. It holds no API key; API keys
are for agents and automation only (#439). Only members of `forge-admins` may use the Launchpad and change Forge; other
users may only read through the API.

There is no self sign-up. An administrator adds each person (the pool ID is the `UserPoolId` output of
`PervaxisForge-Identity`; use the person's work address):

```powershell
aws cognito-idp admin-create-user --user-pool-id <pool-id> --username <email> `
  --user-attributes Name=email,Value=<email> Name=email_verified,Value=true --desired-delivery-mediums EMAIL `
  --profile pervaxis-forge
aws cognito-idp admin-add-user-to-group --user-pool-id <pool-id> --username <email> --group-name forge-admins `
  --profile pervaxis-forge
```

Cognito emails a temporary password. At first sign-in the person sets a new password and an authenticator app.
To remove access: `aws cognito-idp admin-remove-user-from-group` (or `admin-disable-user`), then
`admin-user-global-sign-out`.
