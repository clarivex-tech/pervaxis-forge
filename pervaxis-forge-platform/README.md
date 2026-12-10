# Forge platform

CDK app for the AWS account that runs Forge itself: account `024711275595` (Forge), region `us-east-1`.
Plan and decisions: [docs/FORGE_PLATFORM_ACCOUNT_PLAN.md](../docs/FORGE_PLATFORM_ACCOUNT_PLAN.md).

| Stack | Contents |
|---|---|
| `PervaxisForge-Data` | VPC (public subnets, no NAT), PostgreSQL `pervaxis-forge-db` (db.t4g.micro, no backups, deletion protection, TLS required, RDS-managed rotated password) |
| `PervaxisForge-Ui` | Launchpad bucket and CloudFront distribution |
| `PervaxisForge-Api` | Lambda `pervaxis-forge-api` (.NET 10, outside a VPC), HTTP API, API key and Press Infra token secrets |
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
