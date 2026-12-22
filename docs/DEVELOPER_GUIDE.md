# Forge Developer Guide

For developers (and the AI assistants they work with) who pick up stories on the **Forge Kanban** board. Read this once
end to end, then keep it open while you work. AI assistants read the short rules in [AGENTS.md](../AGENTS.md); this guide
is the longer explanation behind them. **The mandatory step-by-step process for every issue is
[DEVELOPER_PROTOCOL.md](DEVELOPER_PROTOCOL.md).**

Board: https://github.com/orgs/clarivex-tech/projects/6

---

## 1. What Forge is

Forge is Clarivex's internal platform for starting a new business product (a **vertical**) quickly:

1. **Enroll a vertical** (one per business domain).
2. **Press Infra** creates the vertical's default AWS resources in its own AWS account (chat usage table, Cognito).
3. **Generate a print**: a ready-to-run REST API or Angular app, built from templates and filled from the vertical's
   values. Forge pushes it to a private repository in the `clarivex-studio` GitHub organization (`main` + `develop`).

People use it through the **Launchpad** (the Angular wizard). Read `README.md` first for the overview, then the specs in
`docs/` that your story links to.

Words you will see: **vertical** (a business domain), **print** (generated code), **Press Infra** (default AWS resources
for a vertical), **domain account** (the AWS account that holds one vertical's environment), **Forge account** (the AWS
account that runs Forge itself).

---

## 2. Repository map

| Folder | What it is | Stack |
|---|---|---|
| `pervaxis-forge-api/` | Forge API and the generation Engine (`Pervaxis.Forge.Api`, `Pervaxis.Forge.Engine`, tests) | .NET 10, ASP.NET Core minimal API, PostgreSQL |
| `pervaxis-forge-launchpad/` | The wizard UI | Angular 21, Nx, Angular Material, Signals |
| `pervaxis-forge-infra/` | Press Infra: AWS resources created for each vertical | TypeScript, AWS CDK, cdk-nag |
| `pervaxis-forge-platform/` | The AWS account that runs Forge itself | TypeScript, AWS CDK |
| `pervaxis-cognito-token-generation/` | The pre-token Lambda handler, shared by Press Infra and a print template | Python |
| `docs/` | Specs, plans, this guide, `BACKLOG.md` | Markdown |
| `.github/workflows/` | CI and deploy pipelines | GitHub Actions |

Specs that matter most: `FORGE_PRESS_INFRA_V1_SPEC.md`, `FORGE_PLATFORM_ACCOUNT_PLAN.md`, `FORGE_GITHUB_STUDIO_SPEC.md`,
`FORGE_TECHNICAL_SPECIFICATION.md`, `FORGE_SOLUTION_STRUCTURE.md`. Roadmap and known issues: `docs/BACKLOG.md`.

---

## 3. What a merge does (read this twice)

**Merging to `develop` deploys to AWS automatically.**

| You change | What happens after the merge to `develop` |
|---|---|
| `pervaxis-forge-api/**` | `forge-deploy` builds, applies database migrations and updates the live Forge API Lambda |
| `pervaxis-forge-launchpad/**` | `launchpad-deploy` builds and publishes the live Launchpad UI |
| `pervaxis-forge-infra/**` | Nothing deploys by itself, but the wizard's next Press Infra run uses your new code (it runs from `develop`) |
| `pervaxis-forge-platform/**` | Nothing deploys by itself; the owner applies it with CDK |

That is why **only the owner merges**, and why every PR must be green first. The one exception is an agent running with
`AUTO_APPROVE=true` (see [DEVELOPER_PROTOCOL.md](DEVELOPER_PROTOCOL.md) section 0): it merges its own PR into `develop`,
only when every check passes. `main` is only for releases (owner merges `develop` into `main`).

AWS accounts, by name (ask the owner for IDs and access; never put IDs, keys or emails in code or PR text):
- **Forge account**: runs the hosted Forge (API Lambda, PostgreSQL, Launchpad UI).
- **Domain accounts**: one per vertical and environment, for example the `onboardtest` dev account used for testing.
- **Management account**: only the owner uses it.

You do **not** need AWS access to complete most stories. If a story needs it, the owner will set it up for you.

---

## 4. Set up your machine

| Tool | Version | Why |
|---|---|---|
| .NET SDK | 10.0.100 (`global.json`) | API and Engine |
| Node.js + npm | Node 24, npm 11 | Launchpad, infra, platform. CI uses Node 24; the lock files are written by npm 11 and older npm rejects them |
| Git + GitHub CLI (`gh`) | recent | branches and PRs |
| Python | 3.13+ (optional) | only to run the token handler tests locally; CI runs them |
| AWS CLI v2 | recent (optional) | read-only checks, only when a story needs it |

Windows with PowerShell is the main setup. Use `;` (not `&&`) to chain commands in Windows PowerShell 5.

**Running things locally**
- **UI only (most UI stories):** set `useMockApi: true` in `pervaxis-forge-launchpad/apps/launchpad/src/environments/environment.ts`
  to use the mock services. **Do not commit that change.** Then `npx nx serve launchpad`.
- **Launchpad with a real API:** the Launchpad signs in with Cognito and never sends an API key. Put the public
  `HostedLoginUrl` and `LaunchpadClientId` outputs of `PervaxisForge-Identity` into `auth` in `environment.local.ts`
  (the client allows `http://localhost:4200`), and run the API with `Forge:Authentication:Scheme` `Both` and the
  `Forge:Oidc` Cognito settings. API keys are for agents and scripts only.
- **API:** needs PostgreSQL. There is no in-memory mode. Set `ConnectionStrings:ForgeDb` in
  [.NET user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) to a local PostgreSQL (for example in
  Docker). Real values live only in user secrets or `appsettings.Development.json`, which is git-ignored. Never commit them.
- **Press Infra / platform:** do not deploy from your machine. Run the tests and `cdk synth`; the owner deploys.

---

## 5. Build, test and lint (run these before every PR)

Run the commands for the folders you changed.

**API and Engine**
```powershell
cd pervaxis-forge-api
dotnet build Pervaxis.Forge.slnx
dotnet test tests/Pervaxis.Forge.Api.Tests/Pervaxis.Forge.Api.Tests.csproj --filter "Category!=Integration"
```
The Engine tests (`Pervaxis.Forge.Engine.Tests`) take about 15 minutes and about 50 of them have been failing since
2026-12-05 (tracked in `docs/BACKLOG.md`). CI reports them but does not block on them. Your change must not add new
failures, and **the Forge API tests must be green**.

**Launchpad**
```powershell
cd pervaxis-forge-launchpad
npm ci
npx nx lint launchpad
npx nx test launchpad
npx nx build launchpad
```

**Press Infra and platform** (run both if you touch either)
```powershell
cd pervaxis-forge-infra      # or pervaxis-forge-platform
npm ci
npm test                     # builds, then runs the unit tests and the cdk-nag security checks
```
CI runs Press Infra tests on PRs. **Platform tests are not in CI yet**, so run them yourself.

**Token handler (only if you touch `pervaxis-cognito-token-generation/`)**
```powershell
python pervaxis-cognito-token-generation/validate-print.py
```

---

## 6. Coding standards

Detailed rules live next to the code: `pervaxis-forge-api/CLAUDE.md` and `pervaxis-forge-launchpad/CLAUDE.md`
(they apply to every assistant, not just Claude). The essentials:

**All code**
- Every change comes with tests. Never delete or weaken a test to make it pass.
- Match the style of the file you are editing. Keep changes small and focused; no drive-by refactors.
- Comments explain why, not what. No commented-out code.

**C# (API and Engine)**
- Every `.cs` file starts with the license header (copy it from any existing file).
- `Nullable` and `TreatWarningsAsErrors` are on. Use `record` and `required` for DTOs. `async` all the way (no `.Result`).
- One class per file. Engine has no HTTP, database or cloud dependencies.
- **NuGet versions are pinned.** Never use `Version="*"`: a floating version broke the build once.
- No logging of secrets or personal data.

**Angular (Launchpad)**
- Every `.ts` file starts with the license header. Standalone components, **Signals only** (no NgRx), Angular Material only.
- Routes are lazy-loaded. All HTTP goes through services in `core/api/`; each real service has a mock with the same
  interface.
- Existing files use **tabs and single quotes**. **Do not run `npm run format` or `prettier --write` on whole files**:
  the default config rewrites them and creates huge diffs. Match the surrounding style by hand.

**CDK (Press Infra and platform)**
- Resource names come only from validated inputs. Every resource carries the standard tags; the tag test lists every
  resource type and fails for a new one until you classify it.
- `cdk-nag` must pass. A suppression needs a written reason.
- Data resources are retained; delete protection follows the environment settings in `lib/config/settings.ts`.
- Sizes are minimal on purpose. Raise them in code (`settings.ts` / `config.ts`), never in the AWS console.

**Security (the repository is public)**
- Never commit secrets, tokens, keys, passwords, personal emails or AWS account IDs. Tokens live in Secrets Manager or
  user secrets. If you see one in the repo or a log, tell the owner immediately.
- Never paste secrets into an AI assistant or a PR description.
- Validate input at API boundaries; use parameterized queries; return clear errors without internals.

---

## 7. Working a story, step by step

1. **Pick.** Open the board, take the top card in **Ready** (if none, ask the owner). Open the issue and read it, the
   specs it links to, and any "Depends on" line. If the story is unclear, ask in the issue before writing code.
2. **Claim.** Assign the issue to yourself and move the card to **In progress**.
3. **Branch** from an up-to-date `develop`, named `feature/<issue number>`:
   ```powershell
   git switch develop; git pull
   git switch -c feature/288
   ```
   The issue number is the only identifier (see the [protocol](DEVELOPER_PROTOCOL.md)). Never commit to `develop` or
   `main` directly.
4. **Build it** (with your assistant, section 8). Commit small and often, in the repo's style:
   `type(scope): what and why`, for example `feat(launchpad): assign a local port to each vertical`.
   Types: `feat`, `fix`, `docs`, `test`, `refactor`, `ci`, `chore`. Scope: `api`, `launchpad`, `press-infra`, `platform`, `prints`.
5. **Check yourself.** Run the section 5 commands for what you touched. Read your own diff
   (`git diff origin/develop`): no stray files, no secrets, no debug code, no unrelated formatting. Update the spec or
   `docs/BACKLOG.md` if behavior changed.
6. **Open the PR** into `develop` (never `main`):
   ```powershell
   git push -u origin HEAD
   gh pr create --base develop
   ```
   Title it `#288 - Short description`, fill in the PR template, and put `Closes #288` in the description so the issue
   closes when it merges. Move the card to
   **In review**. One issue per PR; keep it small (roughly under 400 changed lines). Found something else? Open a new issue.
7. **CI.** Checks run per area (API, Launchpad, Press Infra). Fix red checks. The known red Engine tests are reported
   but do not block; anything else red does.
8. **Review.** The owner reviews and approves. Answer comments with new commits (no force-push once review starts).
9. **Merge.** **The owner merges** (it deploys, see section 3). Then the card goes to **Done**; delete your branch.

Never merge your own PR (the only exception is an `AUTO_APPROVE=true` agent, section 3). Never merge with a red
required check. If an issue cannot go ahead without a decision from the owner, its card goes to **Blocked** with the
question in a comment.

---

## 8. Working with an AI assistant

Any assistant is fine (Kiro, Claude, Copilot, others). All of them read [AGENTS.md](../AGENTS.md), which holds the repo's
rules. The assistant helps you write code; **you** are responsible for what you commit.

**The starter prompt** (the full rules are in [DEVELOPER_PROTOCOL.md](DEVELOPER_PROTOCOL.md), which is mandatory)
```
Follow docs/DEVELOPER_PROTOCOL.md (read it fully first) for GitHub issue #<ISSUE> in clarivex-tech/pervaxis-forge with AUTO_APPROVE=false.
Read the relevant backlog entry for context, but do not expand beyond the issue's scope.
Begin at Step 0 and apply the protocol's Approval mode rules (section 0) at every gate and every question.
Map each acceptance criterion to the proposed implementation and verification; report actual check results.
Preserve local work; if switching or updating branches would overwrite it, stop.
Once the plan is approved, update develop from origin and create feature/<ISSUE> before implementing.
Estimate story points on a Fibonacci scale and set the board's Estimate; set the issue's Priority only if it is empty.
Post the status comments the protocol requires and keep the board card's Status current with scripts/agent-board.ps1.
```

`AUTO_APPROVE=false` keeps you in charge of every gate. `AUTO_APPROVE=true` lets the agent decide, merge into
`develop` when green, or move the card to **Blocked** with a question for you. To work through the whole **Ready**
column unattended, run `.\scripts\run-next-ticket.ps1 -Tool claude` (protocol section 12).

**Short prompts.** [agent/INDEX.md](../agent/INDEX.md) lists the skills and their prompts, for example
`Implement ticket #<number>.` or `Create a GitHub ticket for this requirement: <requirement>.` Generated prints list
their CRUDA skills in their own `agent/INDEX.md`.

**Rules of thumb**
- **Plan first, then code.** Ask for a plan and read it before the assistant edits files.
- **Verify, don't trust.** Run the build and tests yourself. If the assistant says "this works", check it.
- **Small steps.** One focused change per prompt; commit when it works.
- **Stop and ask the owner** if the assistant wants to: add or upgrade a dependency, change a workflow, touch AWS, auth,
  permissions or database migrations, delete data, disable a check, or skip or delete a test.
- **Watch for invention.** Assistants make up package names, API calls and file paths. Confirm they exist.
- **No secrets in prompts.** Do not paste tokens, passwords, account IDs or customer data.
- **Keep sessions focused** on one story. Start a new session for the next one.

**Review checklist before you open the PR**
- [ ] Does the diff do exactly what the issue asks, and nothing else?
- [ ] Are there tests for the new behavior, and do they pass?
- [ ] Did the build and lint pass for every project I touched?
- [ ] No secrets, account IDs, emails or debug output?
- [ ] License headers present on new `.cs` / `.ts` files; no whole-file reformatting?
- [ ] Docs, spec or backlog updated if behavior changed?

---

## 9. Safe, or ask first?

| Safe to do on your own | Ask the owner first |
|---|---|
| Code, tests and docs for your story | Anything that touches AWS (deploys, Press Infra runs, account setup, IAM) |
| Branches, commits, PRs | Authentication, permissions, tokens, secrets |
| Local runs and mocks | Database migrations |
| Reading logs and docs | `.github/workflows/**` changes |
| | Adding or upgrading dependencies |
| | Deleting data, resources or branches that are not yours |
| | Anything marked Phase 3 or security |

---

## 10. Definition of done

- Acceptance criteria in the issue are met.
- Tests added and passing; build and lint clean for every touched project.
- PR uses the template, links the issue (`Closes #N`) and is small and focused.
- CI is green (apart from the known Engine tests).
- Docs updated where behavior changed.
- Owner approved and merged; the card is in **Done**.

---

## 11. Known gotchas

- **Public repo:** treat everything you commit as public.
- **Hosted API limit:** a request through the hosted API stops after 30 seconds. Long work needs "start, then poll for
  status" (Press Infra runs already work this way).
- **Windows PowerShell 5:** a native command that writes to stderr can look like an error even when it succeeded. Check
  the exit code before assuming failure.
- **Locked files:** `dotnet build` fails while a local API is running from the same folder. Stop it first.
- **Press Infra changes affect real accounts** on the next wizard run. Test them with `npm test` and `cdk synth`, and
  let the owner run the preview and deploy.

## 12. Help

Stuck for more than 30 minutes, or unsure whether something is safe: ask the owner in the issue, with what you tried and
the exact error message.
