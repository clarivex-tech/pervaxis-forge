# Instructions for AI coding assistants

This file is the single source of rules for every assistant working in this repository (Kiro, Claude, Copilot, Codex,
Cursor and others). Tool-specific files (`CLAUDE.md`, `.github/copilot-instructions.md`, `.kiro/steering/`) only point
here. The full human guide is [docs/DEVELOPER_GUIDE.md](docs/DEVELOPER_GUIDE.md).

## Start every task like this
1. Read the GitHub issue you were given, the specs it links to (`docs/`), and the project notes for the folder you will
   change (`pervaxis-forge-api/CLAUDE.md`, `pervaxis-forge-launchpad/CLAUDE.md`, `pervaxis-forge-infra/README.md`).
2. Give the user a short plan (files, tests, risks) and wait for their OK before editing. When the prompt says
   `AUTO_APPROVE=true`, follow the protocol's Approval mode (section 0) instead.
3. Work on a branch `feature/<issue#>` cut from `develop`. Never commit to `develop` or `main`. Pull requests go into
   `develop` only, titled `#<issue#> - Short description`.

The mandatory step-by-step process (understand, plan, approval gate, branch, implement, verify, PR, handover) is
[docs/DEVELOPER_PROTOCOL.md](docs/DEVELOPER_PROTOCOL.md). If it conflicts with this file, stop and ask the owner.
Short prompts and their skills (create a ticket, implement a ticket) are listed in [agent/INDEX.md](agent/INDEX.md).

## Repository map
- `pervaxis-forge-api/` .NET 10 API and generation Engine (PostgreSQL). `pervaxis-forge-launchpad/` Angular 21 wizard
  (Nx, Signals, Angular Material). `pervaxis-forge-infra/` Press Infra (AWS CDK, TypeScript).
  `pervaxis-forge-platform/` the AWS account that runs Forge (CDK). `pervaxis-cognito-token-generation/` shared
  pre-token Lambda (Python). `docs/` specs and backlog.

## Commands (run for every project you touch; report the results)
- API: `cd pervaxis-forge-api; dotnet build Pervaxis.Forge.slnx; dotnet test tests/Pervaxis.Forge.Api.Tests/Pervaxis.Forge.Api.Tests.csproj --filter "Category!=Integration"`
- Launchpad: `cd pervaxis-forge-launchpad; npm ci; npx nx lint launchpad; npx nx test launchpad; npx nx build launchpad`
- Press Infra / platform: `cd pervaxis-forge-infra` (or `-platform`)`; npm ci; npm test`
- Token handler: `python pervaxis-cognito-token-generation/validate-print.py`
- Engine tests are slow and about 50 are known red (see `docs/BACKLOG.md`). Do not add new failures.
- Use `;` to chain commands in Windows PowerShell 5, not `&&`.

## Code rules
- Add or update tests with every change. Never delete, skip or weaken a test to get green.
- Keep the change small and limited to the issue. No unrelated refactors or formatting. One issue per PR.
- Match the style of the file. **Do not run Prettier or `npm run format` over whole files** (the repo uses tabs and
  single quotes; the default config rewrites everything).
- C#: license header on every file; nullable and warnings-as-errors are on; `record` + `required` for DTOs; async all
  the way; **pin NuGet versions** (never `*`).
- Angular: license header on every `.ts`; standalone components; Signals only (no NgRx); Angular Material only; lazy
  routes; HTTP only through `core/api/` services, each with a mock of the same interface.
- CDK: names from validated inputs only; standard tags on every resource and an entry for every resource type in the tag
  test; `cdk-nag` must pass (a suppression needs a written reason); data resources retained; sizes minimal.
- Comments explain why, not what. No commented-out code.

## Security (this repository is public)
- Never write secrets, tokens, keys, passwords, personal emails or AWS account IDs into code, docs, logs, tests or PR
  text. Secrets live in Secrets Manager or user secrets. Do not print secret values, even when you can read them.
- Do not log personal data or request bodies. Validate input at boundaries; parameterize queries.

## Stop and ask the human before
- changing anything that touches AWS (deploys, Press Infra runs, account setup, IAM, permissions), authentication,
  tokens or secrets
- database migrations, `.github/workflows/**`, adding or upgrading dependencies
- deleting data, resources, branches or files you did not create
- disabling a check or test, or doing anything the issue does not ask for

With `AUTO_APPROVE=true` these are never approved automatically: move the issue to **Blocked** (protocol section 0.1).

Merging to `develop` deploys to AWS automatically. With `AUTO_APPROVE=false` only the repository owner merges. With
`AUTO_APPROVE=true` an agent may merge its own PR into `develop`, and only when every check passes (protocol section 0,
rule 5). Never approve your own PR, never merge into `main`, and never push to `develop` or `main`.

## Finish like this
Show the user: what changed and why, the commands you ran with their results, anything you could not verify, and the
follow-ups that belong in new issues. Use the PR template (`Closes #<issue>` in the description) and commit messages in
the form `type(scope): summary` (feat, fix, docs, test, refactor, ci, chore).
