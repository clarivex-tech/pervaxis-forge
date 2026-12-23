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

# Ticket Configuration Guide

## Overview

Each repository using ticket management skills needs two configuration files:

1. **`.kiro/ticket-properties.json`** – Defines supported ticket properties, allowed values, defaults
2. **`.kiro/ticket-config.json`** – Repository-specific configuration (owner, board, build commands, approval gates)

These files are **generated and customized per repository**. Forge has its own. Each generated Print has its own.

---

## Configuration Files

### `.kiro/ticket-properties.json`

**Purpose:** Single source of truth for ticket properties

**Location:** Repository root

**Contents:**
- Property definitions (type, default, allowed values)
- Issue templates (story.yml, bug.yml)
- Project board field mappings
- Conventions (branch naming, commit format, PR title format)
- Examples

**Example (Forge):**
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
      "default": "anand-clarivex",
      ...
    },
    ...
  },
  "board": {
    "projectNumber": 6,
    "organization": "clarivex-tech"
  }
}
```

### `.kiro/ticket-config.json`

**Purpose:** Repository-specific configuration and integration points

**Location:** Repository root

**Contents:**
- Repository identity (owner, name, URL)
- GitHub organization and board
- Build/test commands per Print type
- Affected folders mapping
- Default property values
- Approval checkpoints
- Protocol references
- Helper script paths

**Example (Forge):**
```json
{
  "version": "1.0",
  "repository": {
    "owner": "clarivex-tech",
    "name": "pervaxis-forge",
    "isForgeRepo": true
  },
  "github": {
    "organization": "clarivex-tech",
    "projectBoardNumber": 6
  },
  "build": {
    "commands": {
      "api": {
        "build": "cd pervaxis-forge-api; dotnet build Pervaxis.Forge.slnx",
        "test": "cd pervaxis-forge-api; dotnet test tests/..."
      },
      ...
    },
    "affectedFolders": {
      "api": ["pervaxis-forge-api/**"]
    }
  }
}
```

---

## Customizing for Generated Prints

When creating a new Print repository, customize these files:

### 1. `.kiro/ticket-properties.json`

**Customize:**
- `repository.name` and `repository.owner` → Point to Print repo
- `properties.*.default` → Print-specific defaults (e.g., different assignee)
- `properties.labels.allowedValues` → Print-specific labels (can be subset or superset of Forge)
- `board` → Print-specific project board (if one exists; optional)

**Can keep the same:**
- Property types and validation rules (same across all repos)
- Conventions (branch naming, commit format)

### 2. `.kiro/ticket-config.json`

**Customize:**
- `repository.owner` and `repository.name` → Print repository details
- `repository.isForgeRepo` → Set to `false` for Prints
- `github.organization` → Likely `clarivex-studio` for all Prints
- `github.projectBoardNumber` → Print-specific project board (or omit if none)
- `build.commands` → Print-specific build/test commands
- `defaults` → Print-specific defaults (assignee, labels, etc.)

---

## Example: Generated Print Configuration

### For a BFF Print (`clarivex-studio/loanlytic-bff`)

**`.kiro/ticket-properties.json`:**
```json
{
  "version": "1.0",
  "repository": {
    "name": "loanlytic-bff",
    "owner": "clarivex-studio",
    "description": "Loanlytic – Backend Service"
  },
  "properties": {
    "assignee": {
      "type": "string",
      "default": "alice-clarivex",  // Print team lead
      ...
    },
    "labels": {
      "allowedValues": ["bug", "feature", "api", "enhancement", "documentation"]
    },
    ...
  },
  "board": null,  // Print uses simple GitHub issues, no project board yet
  ...
}
```

**`.kiro/ticket-config.json`:**
```json
{
  "version": "1.0",
  "repository": {
    "owner": "clarivex-studio",
    "name": "loanlytic-bff",
    "url": "https://github.com/clarivex-studio/loanlytic-bff",
    "isForgeRepo": false
  },
  "github": {
    "organization": "clarivex-studio",
    "projectBoardNumber": null,  // No project board for now
    "issueTemplates": {
      "story": ".github/ISSUE_TEMPLATE/story.yml",
      "bug": ".github/ISSUE_TEMPLATE/bug.yml"
    }
  },
  "build": {
    "commands": {
      "api": {
        "build": "dotnet build Loanlytic.Bff.slnx",
        "test": "dotnet test tests/Loanlytic.Bff.Tests.csproj"
      }
    }
  },
  "defaults": {
    "assignee": "alice-clarivex",
    "labels": [],
    "size": "M",
    "estimate": 3
  }
}
```

---

## Checklist: Setting Up a New Repository

When adding ticket management skills to a new repository:

- [ ] Copy `TICKET_ARCHITECTURE.md` to `.kiro/skills/docs/`
- [ ] Create `.kiro/ticket-properties.json` (customize for repo)
- [ ] Create `.kiro/ticket-config.json` (customize for repo)
- [ ] Copy shared helpers from Forge:
  - [ ] `.kiro/skills/_shared/detect-print-context.ps1`
  - [ ] `.kiro/skills/_shared/github-integration.ps1`
  - [ ] `.kiro/skills/_shared/git-helpers.ps1`
- [ ] Copy skill definitions:
  - [ ] `.kiro/skills/ticket-properties.md`
  - [ ] `.kiro/skills/ticket-create.md`
  - [ ] `.kiro/skills/ticket-manage.md`
  - [ ] `.kiro/skills/ticket-implement.md`
- [ ] Copy usage guide:
  - [ ] `.kiro/skills/docs/USAGE_EXAMPLES.md`
- [ ] Create `.github/ISSUE_TEMPLATE/story.yml` (or copy from Forge)
- [ ] Create `.github/ISSUE_TEMPLATE/bug.yml` (or copy from Forge)
- [ ] Test: `Show ticket properties` (verify no errors)
- [ ] Test: Create a test issue, then delete it
- [ ] Test: `Implement ticket #<test>` (verify branch/PR creation works)

---

## Configuration Validation

Before using the skills, verify configuration is correct:

```powershell
# Load shared helpers
. .kiro/skills/_shared/detect-print-context.ps1

# Detect context
$context = Detect-PrintContext

# Check results
Write-Host "Repository: $($context.RepositoryName)"
Write-Host "Print Type: $($context.PrintType)"
Write-Host "Tech Stack: $($context.TechStack -join ', ')"

# Verify configuration is loaded
Write-Host "Config loaded: $($context.ConfigObject -ne $null)"
Write-Host "Properties loaded: $($context.PropertiesObject -ne $null)"
```

---

## Troubleshooting

| Issue | Solution |
|---|---|
| "`.kiro/ticket-config.json` not found" | Create the file (copy from Forge, then customize) |
| "Invalid property value" | Check `.kiro/ticket-properties.json` allowed values |
| "Repository owner/name mismatch" | Verify Git remote URL matches config file |
| "Build command failed" | Check `.kiro/ticket-config.json` build commands for your Print type |
| "Assignee not found" | Verify user is member of GitHub organization |

---

## Maintenance

### Keep In Sync

If Forge's configuration changes (new labels, new build commands), update Print configurations:

1. Review changes in `clarivex-tech/pervaxis-forge/.kiro/`
2. Apply similar changes to Print repos as needed
3. Test with `Show ticket properties` to verify

### Add New Properties

If adding a new property (e.g., "component" or "vertical"):

1. Add to `.kiro/ticket-properties.json`
2. Update all skills to use it (ticket-create, ticket-manage, ticket-implement)
3. Test end-to-end

---

## References

- **Architecture:** `.kiro/skills/docs/TICKET_ARCHITECTURE.md`
- **Usage:** `.kiro/skills/docs/USAGE_EXAMPLES.md`
- **Skills:** `.kiro/skills/ticket-*.md`
- **Helpers:** `.kiro/skills/_shared/*.ps1`
