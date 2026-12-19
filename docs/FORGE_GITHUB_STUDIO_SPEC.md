# Forge GitHub: prints into `clarivex-studio` (spec for approval)

Status: approved 2026-12-11. Being built on `feature/forge-github-studio`.

## 1. Goal

When a vertical (product) is onboarded, Forge creates its private repositories in the GitHub organization
`clarivex-studio`, pushes the generated print, and sets up `main` and `develop`, with `develop` as the default branch.
Vertical developers clone and work from `develop`. A product has **two repositories**: `<product>-ui` and `<product>-bff`, each a modular monolith (one repo per print).

## 2. Decisions

| # | Decision | Rejected / later |
|---|---|---|
| G1 | One organization, **`clarivex-studio`**, for all products. Shown read-only; not entered per vertical. | Org per vertical (later, on demand) |
| G2 | **One Forge-level token** for that org, stored in Secrets Manager in the Forge account. Verticals no longer enter or store a token. | Token per vertical (plain text in the database, kept in the browser during enrollment) |
| G3 | Repositories are **private**. | Public (would expose product code, account IDs and endpoints) |
| G4 | Branches `main` and `develop` from the same first commit; **`develop` is the default branch**. | Only `main` |
| G5 | Branch protection on `main` and `develop` **when the plan allows it**. GitHub Free cannot protect private branches: the repo is still created and the wizard shows a note, not an error. Upgrading the org turns protection on with no code change. | Fail the generation |
| G6 | Repository name defaults to `<vertical slug>-<part>` from the build type: Backend Service → `-bff`, Frontend App (incl. Monolithic) → `-ui`, Identity Token Enrichment → `-token-enrichment`. For example `loanlytic-bff`, `loanlytic-ui`. Editable, checked live. | Service name (collides across products in one org); one repo for UI and BFF |
| G7 | No pushing into an existing repository (for now). A taken name means: choose another name or download the ZIP. | Push to existing repo / pull request (later) |
| G8 | Forge's existing **PostgreSQL** keeps verticals and prints; each print record also stores where its code went. | DynamoDB |

## 3. Wizard changes

**Vertical enrollment and settings**
- GitHub step shows **Organization: clarivex-studio** (read-only) and the rules above in one line. No token field, no
  visibility or branch-protection choice (G2, G3, G5).
- Remove the token rotation stub from vertical settings. The Forge token is rotated in Secrets Manager.
- Connectivity check uses the **Forge token** and verifies it can read the org. GitHub does not report a fine-grained token's permissions, so repository creation is first proven by the end-to-end test (section 7).

**Generation wizard: "Source code" section** (replaces the two GitHub checkboxes)
- [x] **Push to a new GitHub repository** (ticked by default)
  - **Repository name**: pre-filled per G6 (for example `loanlytic-bff`); GitHub naming rules (letters, digits, `-`, `_`, `.`, up to
    100 characters); live check shows ✓ available or ✗ taken.
  - **Address preview**: `github.com/clarivex-studio/<name>`.
  - Fixed facts shown: private · `main` + `develop` · default branch `develop`.
- [ ] **Download ZIP** (unticked by default)
- At least one must be ticked. Button: "Generate + Push", "Generate ZIP" or "Generate + Push + ZIP".
- Result card: repository link, clone command for `develop`, and the branch-protection note when it applies.

## 4. Forge API changes

- Settings `Forge:GitHub` (`Organization` = `clarivex-studio`, `TokenSecretId`, `DefaultBranch` = `develop`). New
  secret `pervaxis-forge/github-studio-token` in the Forge platform account (CDK); the value is put in by hand.
- `GenerationRequest`: `pushToGitHub` (bool) and `repositoryName` (string). `createGitHubRepo` is removed.
- `GET /api/v1/github/repositories/{name}/availability`: name rules plus "already exists" check.
- Push sequence (all with the Forge token):
  1. Check the name is free (fails early with a clear 409).
  2. Create the private repo (no auto-init).
  3. Commit the print on branch **`main`** explicitly and push it.
  4. Create `develop` from the same commit; set the default branch to `develop`.
  5. Try branch protection on both; on "not available on this plan" record a warning.
  6. If step 3 or 4 fails, delete the new repo so nothing half-made is left; return a clear error.
- Generation result: `repositoryUrl`, `defaultBranch`, `warnings[]`.
- When a Press Infra environment is selected for a GitHub push, Forge creates that repository environment and sets
  `MAIN_ENVIRONMENT` at repository scope and `AWS_ACCOUNT_ID` and `AWS_REGION` at environment scope, using the vertical's
  stored cloud settings. ZIP-only and unselected-environment generation do not configure GitHub. If configuration fails
  after the push, Forge reports the existing repository so an operator can correct it before retrying.
- The vertical's stored token and GitHub org are no longer used for pushing. The columns stay until a later clean-up
  migration removes them.

## 5. Database (PostgreSQL, G8)

New nullable columns on `generated_services` (migration `AddPrintRepository`):

| Column | Example |
|---|---|
| `RepositoryName` | `loanlytic-bff` |
| `RepositoryUrl` | `https://github.com/clarivex-studio/loanlytic-bff` |
| `DefaultBranch` | `develop` |
| `BranchProtection` | `applied`, `not-available`, `failed` |
| `PushedAt` | timestamp |

Prints downloaded as ZIP only keep these empty.

## 6. What you set up once

1. Create the GitHub organization **`clarivex-studio`** (free plan).
2. Create a fine-grained token, resource owner `clarivex-studio`, **All repositories**, permissions: Administration,
   Contents, Workflows, Variables and Environments read/write, Actions read (Metadata read is added automatically). Expiry 90 days.
   Done: expires 2027-03-15.
3. Give it to Forge: I put it into `pervaxis-forge/github-studio-token` (never into code).

## 7. Tests

- API: name rules, availability (free/taken), push order (`main` then `develop`, default branch), protection
  "not available" becomes a warning, clean-up on failure, ZIP-only skips GitHub, records the repository on the print.
- Launchpad: build and lint; checkbox rules (at least one), name validation and preview.
- End to end: generate a backend print for `onboardtest` from the deployed wizard → repo
  `clarivex-studio/onboardtest-bff` with `main` and `develop`, default `develop`.

## 8. Out of scope

Push to an existing repository or pull requests, organization per vertical, GitHub App instead of a token, GitHub
Actions secrets in the new repo, dropping the old token columns.
