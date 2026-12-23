/*
 ************************************************************************
 * Copyright (C) 2026 Clarivex Technologies Private Limited
 * All Rights Reserved.
 *
 * NOTICE: All intellectual and technical concepts contained
 * herein are proprietary to Clarivex Technologies Private Limited
 * and may be covered by Indian and Foreign Patents,
 * patents in process, and are protected by trade secret or
 * copyright law. Dissemination of this information or reproduction
 * of this material is strictly forbidden unless prior written
 * permission is obtained from Clarivex Technologies Private Limited.
 *
 * Product:   Pervaxis Platform
 * Website:   https://clarivex.tech
 ************************************************************************
 */

# Skill: ticket-create – Create Stories and Bugs

**How to ask:**
```
Create a GitHub ticket for this requirement: <requirement description>
```

**Example:**
```
Create a GitHub ticket for this requirement: the Launchpad wizard should validate that the vertical slug is unique across all enrolled verticals, and labels should include "feature" and "ui", assign to alice-clarivex, estimate 5 points.
```

---

## Overview

The `ticket-create` skill creates well-structured GitHub issues (Stories or Bugs) with consistent properties across any repository. It captures requirements, checks for duplicates, validates properties, and automatically links the issue to the repository's project board (if one exists).

**Works identically in:**
- Forge repository (`clarivex-tech/pervaxis-forge`)
- Generated Print repositories (e.g., `clarivex-studio/loanlytic-bff`)
- Any GitHub repository with `.kiro/ticket-properties.json` and `.kiro/ticket-config.json`

---

## Workflow

### 1. Understand the Requirement

Read the user's requirement and understand:
- **What is the problem or goal?** (business context)
- **Who is affected?** (users, teams, systems)
- **What is the expected outcome?**

### 2. Check for Duplicates

Search existing open issues to avoid creating duplicates:

```powershell
gh issue list --repo <owner/repo> --state open --search "<keywords>"
```

If a matching issue exists, **stop and link it** instead of creating a new one.

### 3. Determine Ticket Type

- **Story** – Feature request, improvement, task
- **Bug** – Something that works incorrectly

### 4. Collect Properties

Prompt the user (or infer from context) for:

- **Assignee** – GitHub username (default from `.kiro/ticket-config.json`)
- **Labels** – Zero or more (e.g., "feature", "ui", "api", "bug")
- **Type** – Story or Bug (determines issue template)
- **Status** – Board status (default: "Backlog")
- **Size** – Complexity (default: "M")
- **Estimate** – Story points on Fibonacci scale (default: 3)

**Validation:**
- Load `.kiro/ticket-properties.json` to get allowed values
- Validate assignee exists in GitHub organization
- Validate labels exist in repository
- Validate other properties are in allowed range

### 5. Fill the Issue Template

Use the appropriate issue template:

**Story (.github/ISSUE_TEMPLATE/story.yml):**
- Why: Problem/goal statement
- What to do: List of changes
- Done when: Observable, checkable acceptance criteria
- Links and dependencies: Related issues, specs, blockers
- Needs the owner's attention?: Approval checkpoints (AWS, auth, secrets, migrations, workflows, dependencies)

**Bug (.github/ISSUE_TEMPLATE/bug.yml):**
- What should happen: Expected behavior
- What happens instead: Actual behavior + exact error
- Steps to reproduce: Step-by-step instructions
- Where: Affected component/environment
- Notes: Screenshots, related links, what you've tried

### 6. Validate Before Creating

**Security checks:**
- ✗ No secrets, tokens, API keys, passwords
- ✗ No personal emails (except public organizational emails)
- ✗ No AWS account IDs or internal infrastructure details
- ✓ All acceptance criteria are checkable (not vague like "works well" or "is fast")

**Scope checks:**
- ✓ Ticket scope fits in one PR
- ✓ No duplicate with open issues
- ✓ No out-of-scope expansion

### 7. Create the Issue

Use `gh issue create` with the collected properties:

```powershell
gh issue create --repo <owner/repo> `
  --title "<title>" `
  --body-file <body-file> `
  --label <label1> --label <label2> `
  --assignee <user>
```

### 8. Add to Project Board (if applicable)

If the repository has a GitHub project board, add the new issue:

```powershell
# For Forge (project 6):
.\scripts\agent-board.ps1 -Issue <number> -Status Backlog
.\scripts\agent-board.ps1 -Issue <number> -Size M
.\scripts\agent-board.ps1 -Issue <number> -Estimate 3

# For generated Print (repository-specific board, if any):
# Use github-integration.ps1 helper to query board and update card
```

### 9. Report Success

Display to the user:
- Issue number: `#<ISSUE>`
- Issue URL: `https://github.com/<owner>/<repo>/issues/<ISSUE>`
- Title and assignee
- Next steps: "Ready for the developer to implement"

---

## Implementation Details

### Dependencies

This skill uses shared helpers from `.kiro/skills/_shared/`:

- **detect-print-context.ps1** – Identify repository, tech stack, project board
- **github-integration.ps1** – Create issues, validate properties, search for duplicates
- Loads **`.kiro/ticket-properties.json`** for allowed property values
- Loads **`.kiro/ticket-config.json`** for repository configuration

### Error Handling

| Error | Action |
|---|---|
| Repository not in Git | Stop and show error message: "Not in a Git repository" |
| `.kiro/ticket-config.json` missing | Stop: "Configuration file not found" |
| `.kiro/ticket-properties.json` missing | Stop: "Properties schema not found" |
| `gh` CLI not installed | Stop: "GitHub CLI not installed. Download from https://cli.github.com" |
| Duplicate issue found | Stop: "Similar issue already exists: #<issue>. Link to it instead?" |
| Invalid assignee | Stop: "Assignee '<user>' not found in organization" |
| Invalid label | Stop: "Label '<label>' does not exist. Valid labels: ..." |
| Secret detected in title/body | Stop: "Issue contains what appears to be a secret. Remove and retry" |
| Issue creation fails | Stop with GitHub error: `gh` CLI error message |

### Approval Gates

This skill respects approval checkpoints from `AGENTS.md`:

- If the issue touches AWS, authentication, secrets, migrations, workflows, or dependencies, the user must explicitly flag it
- The created issue includes the `needs-owner-approval` label if any checkpoint applies
- The developer is required to get the owner's explicit approval before implementation

---

## Examples

### Example 1: Create a Feature Story

**User input:**
```
Create a GitHub ticket for this requirement: add caching support to the API, including tests and documentation
```

**Skill steps:**

1. Parse requirement: "add caching support"
2. Search: `gh issue list --search "caching"` → no duplicates
3. Determine type: "Story" (it's a feature)
4. Collect properties:
   - Assignee: anand-clarivex (default)
   - Labels: ["enhancement", "api"]
   - Type: Story
   - Size: M (default)
   - Estimate: 5 (user provided)
5. Fill template (story.yml):
   - Why: "API responses are slow. Caching will reduce latency and improve user experience."
   - What to do:
     - Add Redis integration to API
     - Cache GET endpoints (TTL 5 minutes)
     - Add tests for cache hit/miss scenarios
     - Update README with caching configuration
   - Done when:
     - API GET endpoints cache successfully for 5 minutes
     - Cache invalidation clears on write operations
     - Tests verify cache behavior
     - Benchmarks show 50% reduction in response time
   - Links: docs/CACHING_SPEC.md
6. Validate: No secrets, all criteria checkable ✓
7. Create: `gh issue create --title "Add caching support to API" --body-file ... --label "enhancement" --label "api" --assignee "anand-clarivex"`
8. Result: **#461 – Add caching support to API**
   - URL: https://github.com/clarivex-tech/pervaxis-forge/issues/461
   - Assigned to: anand-clarivex
   - Labels: enhancement, api
   - Board: Added to Backlog, Size M, Estimate 5

---

### Example 2: Create a Bug Report

**User input:**
```
Create a bug ticket: Launchpad crashes when saving a vertical with very long name (>200 chars)
```

**Skill steps:**

1. Parse requirement: "Launchpad crashes on long vertical name"
2. Search: `gh issue list --search "Launchpad crash long name"` → no duplicates
3. Determine type: "Bug" (it's broken behavior)
4. Collect properties:
   - Assignee: anand-clarivex (default)
   - Labels: ["bug", "ui"]
   - Type: Bug
   - Size: S (small fix, likely)
   - Estimate: 2 (small)
5. Fill template (bug.yml):
   - What should happen: Launchpad should accept vertical names up to 100 characters and trim or validate gracefully
   - What happens instead: Browser console error "Maximum call stack size exceeded"; UI becomes unresponsive
   - Steps to reproduce:
     1. Open Launchpad wizard
     2. Navigate to "Vertical Identity" step
     3. Enter name: "This is a very long vertical name that exceeds two hundred characters in length to test the system boundary conditions and see if the form field has proper validation rules in place before submitting"
     4. Click next
   - Where: Launchpad, Chrome on macOS
   - Notes: Error appears in browser developer tools console; reproducible 100% of the time
6. Validate: No secrets, steps clear and reproducible ✓
7. Create: `gh issue create --title "Bug: Launchpad crashes on long vertical name" --body-file ... --label "bug" --label "ui" --assignee "anand-clarivex"`
8. Result: **#462 – Bug: Launchpad crashes on long vertical name**
   - Assigned to: anand-clarivex
   - Labels: bug, ui
   - Board: Added to Backlog, Size S, Estimate 2

---

### Example 3: Create in a Generated Print Repository

**User input (from within print repo):**
```
Create a GitHub ticket for this requirement: add OpenTelemetry tracing to service handlers
```

**Skill steps:**

1. Detect context: Repository is `clarivex-studio/loanlytic-bff` (a generated API print)
2. Load `.kiro/ticket-config.json` for loanlytic-bff
3. Load `.kiro/ticket-properties.json` for loanlytic-bff (may have different defaults/labels than Forge)
4. Parse requirement: "add tracing"
5. Search in `clarivex-studio/loanlytic-bff`: no duplicates
6. Determine type: "Story"
7. Collect properties (using Print-specific schema):
   - Assignee: default from Print config
   - Labels: Print-specific labels
   - Estimate: 8
8. Create issue in `clarivex-studio/loanlytic-bff` (not Forge!)
9. Result: **#5 – Add OpenTelemetry tracing**
   - Repo: clarivex-studio/loanlytic-bff
   - Board: Added to Print's project board (if one exists)

---

## Testing

**Manual tests** (before marking Done):

1. **In Forge repo:**
   - [ ] Create a Story with minimal properties
   - [ ] Create a Story with custom properties (labels, assignee, estimate)
   - [ ] Create a Bug
   - [ ] Verify issue appears on project board (project 6) with correct status/size/estimate
   - [ ] Verify no secrets accepted
   - [ ] Verify duplicate detection works

2. **In a generated Print repo (Phase II):**
   - [ ] Create a Story in Print repo
   - [ ] Verify issue is created in correct repository (not Forge)
   - [ ] Verify Print-specific properties are applied

**Coverage:**
- Duplicate detection (gh issue list)
- Property validation (assignee, labels, type)
- Secret detection (tokens, keys, PII)
- Template filling (Story vs Bug)
- Issue creation (gh issue create)
- Board updates (project 6 for Forge, or Print-specific board)
- Error messages (all error paths)

---

## Conventions & References

- **Branch naming:** `feature/<ISSUE>`
- **Commit messages:** `type(scope): summary`
- **PR title:** `#<ISSUE> - Short description`
- **Issue templates:** `.github/ISSUE_TEMPLATE/story.yml`, `bug.yml`
- **Configuration:** `.kiro/ticket-properties.json`, `.kiro/ticket-config.json`
- **Shared helpers:** `.kiro/skills/_shared/detect-print-context.ps1`, `github-integration.ps1`
- **Protocol:** docs/DEVELOPER_PROTOCOL.md, AGENTS.md, docs/DEVELOPER_GUIDE.md

---

## Next

After ticket-create is verified, teams can:
1. Create tickets with consistent properties
2. Use ticket-manage to update properties
3. Use ticket-implement to implement the full workflow (plan → code → test → PR → merge)
