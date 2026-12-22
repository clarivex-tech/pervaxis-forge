# Press Infra

Creates the default AWS resources a Pervaxis domain and environment need, and publishes their IDs to SSM Parameter
Store so Forge can generate prints that work without manual setup. Spec: [`docs/FORGE_PRESS_INFRA_V1_SPEC.md`](../docs/FORGE_PRESS_INFRA_V1_SPEC.md).

**Current scope:** the chat usage DynamoDB table, the Identity stack (Cognito), the Hosting stack (UI and BFF), and optional Foundation, development Database and Integrations stacks. The Knowledge Base is added later.

One AWS account holds exactly one domain and environment, for example `loanlytic-dev` (spec decision D1).

## What it creates

| Stack | Resource | Name | Published to SSM |
|---|---|---|---|
| `PressInfra-<domain>-<env>-Chat` | DynamoDB table (keys `tenantId` / `meterMonth`, on-demand) | `<domain>-<env>-usage` | `/pervaxis/<domain>/<env>/chat/usage-table` |
| `PressInfra-<domain>-<env>-Foundation` (opt-in) | Monthly USD budget with 80% and 100% email alerts to the owner | `<domain>-<env>-budget` | `/pervaxis/<domain>/<env>/contract-version`, `region` |
| `PressInfra-<domain>-dev-Database` (opt-in) | Public PostgreSQL with an RDS-managed credential and no ingress by default | `<domain>-dev-db` | `/pervaxis/<domain>/dev/db/endpoint`, `port`, `name`, `secret-arn` |
| `PressInfra-<domain>-<env>-Integrations` (opt-in) | Uninitialized Frappe credential secret | `<domain>-<env>-frappe` | `/pervaxis/<domain>/<env>/integrations/frappe/secret-arn`, `base-url` |
| `PressInfra-<domain>-<env>-Hosting` | S3 bucket (private) and CloudFront distribution for the UI | generated bucket name | `/pervaxis/<domain>/<env>/hosting/ui-url`, `ui-bucket`, `ui-distribution-id` |
| | Lambda function (.NET 10) with a Function URL for the BFF; its role may call only the chat model (`CHAT` in `lib/config/settings.ts`, set as `Chat__ModelId`) through its inference profile | `<domain>-<env>-bff` | `.../hosting/bff-url`, `bff-function-name` |
| | GitHub OIDC deploy roles, one per repository (`clarivex-studio/<domain>-bff` and `-ui`, GitHub environment `<env>`) | `<domain>-<env>-bff-deploy`, `<domain>-<env>-ui-deploy` | `.../hosting/bff-deploy-role-arn`, `ui-deploy-role-arn` |
| | BFF alarms (failed invocations; 5xx responses), emailed to the owner through an SNS topic (confirm the subscription email once), and saved Logs Insights queries for the BFF log group (by correlation ID, by user, failed requests, errors, slow requests) | `<domain>-<env>-bff-errors`, `-bff-5xx`, `-bff-alarms`; queries under `pervaxis/<domain>-<env>/bff/` | - |

## Inputs

| Input | Example | Rule |
|---|---|---|
| `AccountId` | `123456789012` | 12 digits; the AWS profile must belong to this account |
| `Region` | `us-east-1` | optional, defaults to `us-east-1` |
| `Domain` | `loanlytic` | 3–30 lowercase letters, digits or single hyphens, starts with a letter |
| `Environment` | `dev` | `dev`, `stage` or `prod` |
| `Owner` | `ops@clarivex.tech` | email address |
| `CostCenter` | `CLV-LOAN` | 1–32 letters, digits, hyphens or underscores |

The Foundation stack is off by default, including in the wizard's Press Infra run. To include it in a manually
configured CDK app, pass `-c foundation=true`; optionally set `-c monthlyBudget=<positive USD amount>` (default 50,
at most two decimal places). The existing owner input receives the budget alerts.

The Database stack is also off by default and is permitted only for `dev`: opt in with `-c database=true`. The wizard's Press Infra run includes it in `dev` by default (workflow input `database`): it finds the account's default VPC and two public subnets through the read-only CDK lookup role and passes them as the `VpcId`, `PublicSubnetA` and `PublicSubnetB` parameters, and sets `-c databasePublicAccess=true`. That opens the database port to any IPv4 address (TLS required, password in Secrets Manager), because the hosted BFF is a Lambda outside any VPC with no fixed address; the Forge platform database makes the same choice. Press Infra also configures the BFF Lambda (handler `Pervaxis.Bff`, Production settings, the connection without a password, the secret, startup migrations and the CORS origin); the print's pipeline uploads only the code (issue #372).
It requires CloudFormation parameters `VpcId`, `PublicSubnetA`, and `PublicSubnetB` for an existing VPC and two
public subnets in different Availability Zones. `InstanceClass` defaults to `db.t4g.micro`. The synthesis context
`databaseCidrs` defaults to empty; it accepts up to five comma-separated IPv4 CIDRs with prefix lengths 1–32. It rejects
open-world `0.0.0.0/0`. Changing it requires synthesizing again. Access uses port 15432 and requires TLS. The database retains seven days of backups and takes a final
snapshot; deletion protection must be explicitly disabled by an authorized operator before deletion. RDS manages the
credential; only its secret ARN is published. An operator must verify networking, snapshot restoration and credential
recovery separately in a test account.

The Integrations stack is off by default, including in the wizard. Opt in with `-c integrations=true` and set the
CloudFormation parameter `FrappeBaseUrl` to the actual HTTPS site before use; its default is a non-routable placeholder.
The secret starts without a value. An authorized operator must add the external `apiKey` and `apiSecret` through
Secrets Manager, without logging or sharing them. To rotate, create replacement credentials in Frappe, update the
secret manually, verify the integration, then revoke the old credentials. The secret is retained on stack removal.

## Prerequisites

- Node.js 22 or later, npm and the AWS CLI.
- An AWS profile for the target account, for example `loanlytic-dev`.

## One-time setup per account

CDK bootstrapping creates a small CDK helper stack (`CDKToolkit`) in the account. Do it once, with approval:

```powershell
cd pervaxis-forge-infra
npm ci
npx cdk bootstrap aws://<account-id>/us-east-1 --profile <profile>
```

## Deploy

```powershell
.\scripts\deploy.ps1 -Profile loanlytic-dev -AccountId 123456789012 -Domain loanlytic -Environment dev `
  -Owner ops@clarivex.tech -CostCenter CLV-LOAN
```

The script:

1. Stops if the profile belongs to a different account, or the account is not bootstrapped.
2. Runs the tests and cdk-nag security checks, and stops if any fail.
3. Shows the changes. If there are none, it stops without deploying.
4. Asks you to type `DEPLOY`. If a change could replace or delete a data resource, it asks you to type
   `REPLACE <domain>-<env>` instead.
5. Deploys and prints the published SSM value. Stack outputs are saved in `outputs/` (not committed).

Check the result:

```powershell
aws ssm get-parameter --name /pervaxis/loanlytic/dev/chat/usage-table --profile loanlytic-dev
```

## Standards (apply to every stack)

| Standard | Where | Spec |
|---|---|---|
| Inputs validated, all problems reported at once | `lib/config/inputs.ts` | R1 |
| Names `<domain>-<env>-<purpose>`, stacks `PressInfra-<domain>-<env>-<Area>` | `lib/config/naming.ts` | R3.1, R3.3 |
| Standard tags on every resource, applied once per stack | `lib/config/tags.ts` | R3.2–R3.6 |
| Data resources tagged `pervaxis:data-classification` | `classifyData(...)` | R3.5 |
| Data resources retained when a stack is deleted | each stack | R5.1 |
| Deletion and termination protection per environment | `lib/config/settings.ts` | R5.2 |
| Published values only under `/pervaxis/`, never secret values | `lib/constructs/published-parameter.ts` | R7 |
| cdk-nag (AWS Solutions rules): any finding fails the build | `lib/press-infra.ts`, `test/nag.test.ts` | R11.2 |
| Every resource type must be classified taggable or not | `test/tags.test.ts` | R3.7 |

### Environment settings

| Setting | dev | stage | prod |
|---|---|---|---|
| Usage table deletion protection | off | on | on |
| Stack termination protection | off | off | on |
| Point-in-time recovery | on | on | on |

### Resources AWS does not allow to be tagged

| Resource type | Note |
|---|---|
| `AWS::CDK::Metadata` | CDK version reporting only |
| `AWS::EC2::SecurityGroupIngress` | Rules inherit the security group's tags. |
| `AWS::SNS::Subscription`, `AWS::SNS::TopicPolicy` | Belong to the alarm topic, which is tagged. |
| `AWS::Logs::QueryDefinition` | Saved queries; the log group they read is tagged. |

## Tests

```powershell
npm test
```

Runs the TypeScript build, then the tests in `test/`: input validation and naming, the chat stack's settings per
environment, tags on every resource, and cdk-nag. `npm run synth` needs the inputs as context, for example
`npm run synth -- -c account=123456789012 -c domain=loanlytic -c environment=dev -c owner=ops@clarivex.tech -c costCenter=CLV-LOAN`.

## Adding a stack

1. Add the area to `STACK_AREAS` in `lib/config/naming.ts`.
2. Create the stack in `lib/stacks/`, using `resourceName`, `parameterPath`, `PublishedParameter` and the environment
   settings. Call `classifyData` on data resources and use `RemovalPolicy.RETAIN` for them.
3. Create it in `buildPressInfra` (`lib/press-infra.ts`) and call `applyStandardTags`.
4. Add each new resource type to `TAGGABLE` or `NOT_TAGGABLE` in `test/tags.test.ts` (and to the table above).
5. Add a test file for the stack. Fix cdk-nag findings; suppress one only with `NagSuppressions` and a written reason.
