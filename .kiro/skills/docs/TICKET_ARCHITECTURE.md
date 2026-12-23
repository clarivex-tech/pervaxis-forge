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

# Ticket Management Skills – Architecture

## Overview

Three reusable Kiro skills enable end-to-end ticket lifecycle management across any repository (Forge, generated Prints, or any GitHub repository). Skills integrate with GitHub Issues, GitHub CLI (`gh`), and Git—with no hardcoded repository references.

**Skills:**
1. `ticket-properties` – Lookup and validate ticket properties
2. `ticket-create` – Create Stories and Bugs
3. `ticket-manage` – Update ticket properties and status
4. `ticket-implement` – Implement, test, PR, and link

## Design Principles

### 1. Repository-Agnostic
- Skills work identically in Forge repo, generated Prints, or any GitHub repository
- No hardcoded repository names, URLs, or organization references
- Repository context detected automatically at runtime

### 2. Single Source of Truth for Properties
- `.kiro/ticket-properties.json` defines all supported ticket properties for each repository
- Schema includes: property name, type, allowed values, defaults, constraints
- All skills load from this schema; changes propagate automatically

### 3. Configuration-Driven
- `.kiro/ticket-config.json` defines repository-specific settings:
  - Repository owner, name, GitHub organization
  - Project board ID (if applicable)
  - Build/test commands per tech stack
  - Default assignee, labels, workflows
- Shared helpers use configuration to adapt to each repository's needs

### 4. Shared Helper Infrastructure
- Three PowerShell helpers in `.kiro/skills/_shared/`:
  - `detect-print-context.ps1` – Identify repository, tech stack, build commands
  - `github-integration.ps1` – Wrapper around `gh` CLI for issues and PRs
  - `git-helpers.ps1` – Branch management, commits, PR creation

### 5. Explicit Approval Before Merge
- All skills require explicit human approval before PR merging
- Never automatic merge, even with `AUTO_APPROVE=true`
- Follows DEVELOPER_PROTOCOL.md approval gates

### 6. No Test Weakening
- Implementation must pass all existing tests
- New tests added with every feature
- Never delete, skip, or weaken tests to achieve green builds

## Architecture Diagram

```
User Request
     ↓
  Skill (ticket-create, ticket-manage, ticket-implement)
     ↓
  Loads: .kiro/ticket-properties.json (property schema)
  Loads: .kiro/ticket-config.json (repo configuration)
     ↓
  Shared Helpers:
  ├── detect-print-context.ps1 (identify repo, tech stack, build commands)
  ├── github-integration.ps1 (gh CLI wrapper for issues/PRs)
  └── git-helpers.ps1 (branch, commit, PR management)
     ↓
  GitHub CLI (gh issue, gh pr, etc.)
  Git (git branch, git commit, git push)
     ↓
  GitHub Repository (create issues, PRs, board updates)
```

## File Structure

```
.kiro/
├── ticket-properties.json              # Property schema (Forge-specific)
├── ticket-config.json                  # Repository configuration (Forge-specific)
├── skills/
│   ├── ticket-properties.md            # Skill: lookup & validate properties
│   ├── ticket-create.md                # Skill: create Stories/Bugs
│   ├── ticket-manage.md                # Skill: update properties & status
│   ├── ticket-implement.md             # Skill: implement, test, PR, link
│   ├── _shared/
│   │   ├── detect-print-context.ps1
│   │   ├── github-integration.ps1
│   │   └── git-helpers.ps1
│   └── docs/
│       ├── TICKET_ARCHITECTURE.md      # This file
│       ├── TICKET_PROPERTIES.md        # Property reference
│       ├── TICKET_CONFIG.md            # Configuration guide
│       └── USAGE_EXAMPLES.md           # Sample prompts
```

## Workflow: ticket-create Example

```
User: "Create a GitHub ticket for this requirement: add user authentication"

1. ticket-create.md
   ├─ Parse requirement
   ├─ Check for duplicates (gh issue list --search)
   ├─ Load .kiro/ticket-properties.json (allowed properties, defaults)
   ├─ Load .kiro/ticket-config.json (repo owner, labels, board)
   ├─ Prompt: Type? Assignee? Labels? Size? Estimate?
   ├─ Call detect-print-context (identify repo for GitHub org)
   ├─ Call github-integration (validate properties, create issue)
   ├─ Update board (if applicable)
   └─ Report issue number and link
```

## Shared Helpers

### detect-print-context.ps1

**Purpose:** Auto-detect repository identity, tech stack, and build commands.

**Outputs:**
```powershell
$context = @{
    RepositoryOwner = "clarivex-tech"           # GitHub org
    RepositoryName = "pervaxis-forge"           # Repo name
    RepositoryUrl = "https://github.com/..."    # Full URL
    IsForgeRepo = $true                         # Boolean: is this Forge?
    TechStack = @("dotnet", "angular", "typescript")
    PrintType = "api"                           # "api", "ui", "infra", etc.
    BuildCommands = @{
        Build = "dotnet build Pervaxis.Forge.slnx"
        Test = "dotnet test tests/... --filter Category!=Integration"
    }
    ConfigPath = ".kiro/ticket-config.json"
    PropertiesPath = ".kiro/ticket-properties.json"
}
```

**Usage:**
```powershell
. .kiro/skills/_shared/detect-print-context.ps1
$context = Detect-PrintContext
if ($context.IsForgeRepo) { ... }
```

### github-integration.ps1

**Purpose:** Wrapper around `gh` CLI for repository-agnostic GitHub operations.

**Functions:**
- `Get-GitHubIssue` – Fetch issue details
- `Create-GitHubIssue` – Create new issue
- `Update-GitHubIssue` – Update issue (assignee, labels, etc.)
- `Create-GitHubPullRequest` – Create PR
- `Get-GitHubProjectBoard` – Query board configuration
- `Update-BoardCard` – Update card status/fields (if board exists)
- `Validate-PropertyValue` – Check property against schema

**Usage:**
```powershell
. .kiro/skills/_shared/github-integration.ps1
$issue = Create-GitHubIssue -Title "..." -Body "..." -Labels "bug"
gh issue view $issue.number
```

### git-helpers.ps1

**Purpose:** Manage Git operations (branches, commits, PRs) with safety checks.

**Functions:**
- `Test-RepositoryClean` – Verify no uncommitted changes (except task-related)
- `New-FeatureBranch` – Create feature branch from develop
- `New-Commit` – Make small, meaningful commits
- `Push-FeatureBranch` – Push to origin
- `Create-PullRequest` – Create PR with issue linking

**Usage:**
```powershell
. .kiro/skills/_shared/git-helpers.ps1
New-FeatureBranch -IssueNumber 455
# ... make changes ...
New-Commit -Type "feat" -Scope "skills" -Message "implement shared helpers"
Push-FeatureBranch
```

## Ticket Properties Schema

**`.kiro/ticket-properties.json` structure:**

```json
{
  "version": "1.0",
  "repository": {
    "name": "pervaxis-forge",
    "owner": "clarivex-tech"
  },
  "properties": {
    "assignee": {
      "type": "string",
      "description": "GitHub user to assign the ticket",
      "default": "anand-clarivex",
      "required": false,
      "examples": ["anand-clarivex", "alice-clarivex"]
    },
    "labels": {
      "type": "array",
      "description": "GitHub labels for categorization",
      "default": [],
      "required": false,
      "examples": ["bug", "feature", "api", "ui"],
      "allowedValues": ["bug", "feature", "api", "ui", "infra", ...]
    },
    "type": {
      "type": "enum",
      "description": "Ticket type",
      "default": "Story",
      "required": true,
      "allowedValues": ["Story", "Bug", "Enhancement", "Chore"]
    },
    "status": {
      "type": "enum",
      "description": "Board status (if board exists)",
      "default": "Backlog",
      "required": false,
      "allowedValues": ["Backlog", "Ready", "In progress", "Blocked", "In review", "Done"]
    },
    "size": {
      "type": "enum",
      "description": "Complexity size",
      "default": "M",
      "required": false,
      "allowedValues": ["XS", "S", "M", "L", "XL"]
    },
    "estimate": {
      "type": "number",
      "description": "Story points (Fibonacci)",
      "default": 3,
      "required": false,
      "examples": [1, 2, 3, 5, 8, 13]
    }
  }
}
```

## Repository Configuration

**`.kiro/ticket-config.json` structure:**

```json
{
  "version": "1.0",
  "repository": {
    "owner": "clarivex-tech",
    "name": "pervaxis-forge",
    "url": "https://github.com/clarivex-tech/pervaxis-forge"
  },
  "github": {
    "organization": "clarivex-tech",
    "projectBoardNumber": 6,
    "issueTemplates": [
      ".github/ISSUE_TEMPLATE/story.yml",
      ".github/ISSUE_TEMPLATE/bug.yml"
    ]
  },
  "build": {
    "commands": {
      "api": {
        "build": "cd pervaxis-forge-api; dotnet build Pervaxis.Forge.slnx",
        "test": "cd pervaxis-forge-api; dotnet test tests/Pervaxis.Forge.Api.Tests/Pervaxis.Forge.Api.Tests.csproj --filter \"Category!=Integration\""
      },
      "launchpad": {
        "build": "cd pervaxis-forge-launchpad; npm ci; npx nx build launchpad",
        "test": "cd pervaxis-forge-launchpad; npx nx test launchpad"
      },
      "infra": {
        "build": "cd pervaxis-forge-infra; npm ci",
        "test": "cd pervaxis-forge-infra; npm test"
      }
    },
    "affectedFolders": {
      "api": ["pervaxis-forge-api/**"],
      "launchpad": ["pervaxis-forge-launchpad/**"],
      "infra": ["pervaxis-forge-infra/**", "pervaxis-forge-platform/**"],
      "token": ["pervaxis-cognito-token-generation/**"]
    }
  },
  "defaults": {
    "assignee": "anand-clarivex",
    "labels": [],
    "size": "M",
    "estimate": 3
  }
}
```

## Error Handling & Validation

### Pre-checks
- Verify `gh` CLI is installed and authenticated
- Verify `.kiro/ticket-properties.json` exists and is valid JSON
- Verify `.kiro/ticket-config.json` exists and is valid JSON
- Verify Git repository state (no uncommitted changes unrelated to task)

### Runtime Validation
- Assignee exists in organization
- Labels exist in repository
- Status values match board configuration (if board exists)
- No secrets, tokens, or PII in ticket content

### Error Messages
```
ERROR: gh CLI not found. Install from https://cli.github.com
ERROR: .kiro/ticket-properties.json missing. Create from template: ...
ERROR: Property 'assignee' value 'unknown-user' is not valid. Allowed: [anand-clarivex, alice-clarivex, ...]
ERROR: Repository has uncommitted changes. Commit or stash before proceeding.
```

## Approval Gates (DEVELOPER_PROTOCOL.md)

All skills follow mandatory gates:

1. **Understanding:** Read issue, specs, relevant CLAUDE.md files
2. **Planning:** Propose files to change, tests to add, risks
3. **Approval:** Wait for explicit approval (or continue with AUTO_APPROVE=true via protocol rules)
4. **Implementation:** Follow conventions, add tests with every change
5. **Verification:** Run build/test, report actual results
6. **PR:** Create with `Closes #<issue>`, title includes issue number
7. **Approval before merge:** Always require explicit human approval, never auto-merge
8. **Board updates:** Keep board current with protocol status comments

## Testing Strategy

### Unit Tests
- Test property validation logic
- Test schema loading and defaults
- Test git branch/commit operations
- Test GitHub CLI integration with mock `gh` responses

### Integration Tests (manual)
- End-to-end workflow in Forge repo:
  1. Create a ticket
  2. Update ticket properties
  3. Implement ticket (with approval)
  4. Create PR and verify linking
  5. Merge and confirm board update

- Repeat workflow in a generated Print repo (Phase II)

### Verification Checklist
- [ ] ticket-properties skill lists all properties correctly
- [ ] ticket-create creates issues with correct properties
- [ ] ticket-manage updates properties without data loss
- [ ] ticket-implement follows DEVELOPER_PROTOCOL.md
- [ ] PR auto-links to issue via branch name and PR body
- [ ] Explicit approval required before merge
- [ ] Board updates reflect current status (Forge)
- [ ] Skills work in generated Print repo (Phase II)

## Security & Safety

### Secrets & PII
- Helpers never log secret values
- Validation rejects tickets containing tokens, keys, AWS account IDs
- Git helpers preserve unrelated working-tree changes

### Repository Safety
- Never force-push to `develop` or `main`
- Never auto-merge without explicit approval
- Never weaken or skip tests to achieve green builds
- Commits are small and reversible

## Future Extensions (Out of Scope)

- GitHub App instead of personal token
- Repository-level access control per team
- Slack notifications on ticket status changes
- Jira integration (Print repos may use Jira eventually)
- Automated code review with AI
- Multi-repository ticket linking

---

**Reference:** docs/DEVELOPER_PROTOCOL.md, AGENTS.md, .claude/ guides
