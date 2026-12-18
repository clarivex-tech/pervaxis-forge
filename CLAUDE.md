# Pervaxis Forge (root)

**All rules for AI assistants are in [AGENTS.md](AGENTS.md)** (one source for Claude, Kiro, Copilot and others).
The human guide is [docs/DEVELOPER_GUIDE.md](docs/DEVELOPER_GUIDE.md). Read both before changing anything.

## Git flow
```
feature/<issue#>  ->  develop  ->  main
```
- Work on a branch `feature/<issue#>` cut from `develop`, merged by pull request titled `#<issue#> - Short description`.
  The step-by-step process is [docs/DEVELOPER_PROTOCOL.md](docs/DEVELOPER_PROTOCOL.md).
- `develop` is the integration branch. Merging to it **deploys to AWS automatically**. The owner merges, except that
  with `AUTO_APPROVE=true` an agent merges its own green PR (see the protocol's Approval mode).
- `main` is for releases only (owner merges `develop` into `main`).
- Never commit directly to `develop` or `main`, and never merge a feature branch straight to `main`.

## Folders
- `pervaxis-forge-api/` .NET 10 API and Engine. Notes: `pervaxis-forge-api/CLAUDE.md`
- `pervaxis-forge-launchpad/` Angular 21 wizard. Notes: `pervaxis-forge-launchpad/CLAUDE.md`
- `pervaxis-forge-infra/` Press Infra (AWS CDK). Notes: `pervaxis-forge-infra/README.md`
- `pervaxis-forge-platform/` the AWS account that runs Forge (CDK). Notes: `pervaxis-forge-platform/README.md`
- `pervaxis-cognito-token-generation/` shared pre-token Lambda (Python)
- `docs/` specs, plans and `BACKLOG.md`

Read the spec that your issue links to before you start. Overview: `README.md`; structure and contracts:
`docs/FORGE_SOLUTION_STRUCTURE.md`, `docs/FORGE_TECHNICAL_SPECIFICATION.md`.
