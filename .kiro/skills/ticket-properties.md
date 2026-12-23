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

# Skill: ticket-properties – Lookup and Validate Properties

**How to ask:**
```
Show ticket properties
Show valid values for <property>
```

**Examples:**
```
Show ticket properties
Show valid values for assignee
Show valid values for labels
Show valid values for status
Validate property "assignee" with value "alice-clarivex"
```

---

## Overview

The `ticket-properties` skill is a reference and validation tool. Use it to:
- Discover all supported ticket properties and their allowed values
- Understand property types, defaults, and constraints
- Validate property values before creating or updating tickets
- Get examples of property usage

This is the **single source of truth** for ticket properties. All other skills (ticket-create, ticket-manage, ticket-implement) load from this skill's schema.

---

## Properties

All ticket management skills support these properties (defined in `.kiro/ticket-properties.json`):

| Property | Type | Default | Allowed Values | Required |
|---|---|---|---|---|
| **assignee** | string | anand-clarivex | Any organization member | No |
| **labels** | array | [] | bug, feature, api, ui, infra, documentation, ... | No |
| **type** | enum | Story | Story, Bug | Yes |
| **status** | enum | Backlog | Backlog, Ready, In progress, Blocked, In review, Done | No |
| **size** | enum | M | XS, S, M, L, XL | No |
| **estimate** | number | 3 | 1, 2, 3, 5, 8, 13 (Fibonacci) | No |
| **priority** | enum | null | Urgent, High, Medium, Low | No |

---

## Detailed Property Reference

### assignee
- **Type:** GitHub username or email
- **Default:** `anand-clarivex` (Forge); repository-specific for Prints
- **Validation:** User must exist in GitHub organization
- **Examples:** `anand-clarivex`, `alice-clarivex`, `bob@clarivex.tech`
- **Used by:** ticket-create, ticket-manage, ticket-implement

### labels
- **Type:** Array of strings
- **Default:** Empty array
- **Validation:** Each label must exist in repository
- **Examples:** `["bug"]`, `["feature", "ui"]`, `["enhancement", "api", "documentation"]`
- **Repository labels (Forge):** bug, enhancement, documentation, api, ui, infra, apex-compat, good first issue, help wanted, question, needs-owner-approval
- **Used by:** ticket-create, ticket-manage

### type
- **Type:** Enum
- **Default:** Story
- **Allowed values:** Story, Bug
- **Determines:** Issue template used (story.yml vs bug.yml)
- **Story:** Feature request, improvement, task
- **Bug:** Defect, broken functionality
- **Used by:** ticket-create

### status
- **Type:** Enum
- **Default:** Backlog
- **Allowed values:** Backlog, Ready, In progress, Blocked, In review, Done
- **Mapping (Forge Project Board):**
  - `Backlog` – Not yet scheduled
  - `Ready` – Approved, waiting for implementation
  - `In progress` – Active development
  - `Blocked` – Waiting on external dependency or decision
  - `In review` – PR open, awaiting review
  - `Done` – Merged, complete
- **Used by:** ticket-manage, ticket-implement
- **Note:** For Print repos, status workflow may be simpler

### size
- **Type:** Enum
- **Default:** M
- **Allowed values:** XS, S, M, L, XL
- **Guidance:**
  - **XS** – 1-2 hours; trivial change (typo fix, comment update)
  - **S** – 4 hours; small feature or fix (simple validation, single endpoint)
  - **M** – 1 day; moderate feature (new API endpoint + tests)
  - **L** – 2-3 days; large feature (new service layer, refactor)
  - **XL** – 4+ days; epic (multiple components, complex architecture)
- **Used by:** ticket-manage, planning
- **Note:** Set via `agent-board.ps1 -Size` (Forge) or repository board update

### estimate
- **Type:** Number (Fibonacci)
- **Default:** 3
- **Allowed values:** 1, 2, 3, 5, 8, 13
- **Meaning:** Story points (not hours)
- **Guidance:**
  - **1** – Trivial (1-2 hours)
  - **2** – Small (4-8 hours)
  - **3** – Moderate (1-2 days)
  - **5** – Large (3-4 days)
  - **8** – Very large (5+ days)
  - **13** – Epic (should probably be split)
- **Used by:** ticket-manage, planning
- **Note:** Set via `agent-board.ps1 -Estimate` (Forge) or repository board update

### priority
- **Type:** Enum
- **Default:** null (not set)
- **Allowed values:** Urgent, High, Medium, Low
- **Note:** Organization-level field (not board-specific)
- **Guidance:**
  - **Urgent** – Production outage, critical blocker
  - **High** – Important, blocking other work
  - **Medium** – Normal priority, can be scheduled
  - **Low** – Nice-to-have, can be deferred
- **Used by:** ticket-manage, planning
- **Note:** Set only if issue has no priority yet

---

## Usage Examples

### Show All Properties

**Input:**
```
Show ticket properties
```

**Output:**
```
Ticket Properties (Forge Repository)

Repository: clarivex-tech/pervaxis-forge

PROPERTY: assignee
  Type: GitHub username
  Default: anand-clarivex
  Validation: User must exist in organization
  Examples: anand-clarivex, alice-clarivex

PROPERTY: labels
  Type: Array of strings
  Default: (empty)
  Allowed: bug, feature, api, ui, infra, enhancement, documentation, ...
  Examples: ["bug"], ["feature", "ui", "enhancement"]

PROPERTY: type
  Type: Enum
  Default: Story
  Allowed: Story, Bug
  Determines: Issue template (story.yml or bug.yml)

PROPERTY: status
  Type: Enum
  Default: Backlog
  Allowed: Backlog, Ready, In progress, Blocked, In review, Done
  Board Column: Yes

PROPERTY: size
  Type: Enum
  Default: M
  Allowed: XS, S, M, L, XL
  Guidance: Complexity estimate (hours: XS=2h, S=4-8h, M=1d, L=2-3d, XL=4d+)

PROPERTY: estimate
  Type: Number
  Default: 3
  Allowed: 1, 2, 3, 5, 8, 13 (Fibonacci)
  Guidance: Story points (1=trivial, 3=moderate, 8=large, 13=epic)

PROPERTY: priority
  Type: Enum
  Default: (not set)
  Allowed: Urgent, High, Medium, Low
  Note: Organization-level field
```

### Show Allowed Values for Property

**Input:**
```
Show valid values for labels
```

**Output:**
```
Valid Labels for clarivex-tech/pervaxis-forge:

- bug
- enhancement
- documentation
- api
- ui
- infra
- apex-compat
- good first issue
- help wanted
- question
- needs-owner-approval

(14 labels total)
```

### Validate Property Value

**Input:**
```
Validate property "assignee" with value "alice-clarivex"
```

**Output:**
```
✓ Valid
Assignee "alice-clarivex" is a member of clarivex-tech organization.
```

**Input:**
```
Validate property "assignee" with value "unknown-user"
```

**Output:**
```
✗ Invalid
Assignee "unknown-user" not found in clarivex-tech organization.
Valid assignees: anand-clarivex, alice-clarivex, bob-clarivex
```

---

## Implementation Details

### Schema Source

Properties are defined in repository-specific `.kiro/ticket-properties.json`:

**Forge:** `.kiro/ticket-properties.json` (at repo root)
**Print:** `.kiro/ticket-properties.json` (at Print root)

Each repository has its own schema, allowing customization (e.g., Prints may have different defaults or labels).

### Validation Rules

- **assignee** – Checked against GitHub organization members
- **labels** – Checked against repository label list
- **type** – Must be Story or Bug
- **status** – Must be a valid board status
- **size** – Must be one of XS, S, M, L, XL
- **estimate** – Must be a Fibonacci number (1, 2, 3, 5, 8, 13)
- **priority** – Must be one of Urgent, High, Medium, Low

### Error Messages

```
ERROR: Property "size" value "MEDIUM" is invalid.
Valid values: XS, S, M, L, XL
Suggestion: Did you mean "M" (medium)?
```

---

## Usage in Other Skills

**ticket-create** loads the schema and:
1. Gets allowed values for each property
2. Prompts the user with defaults and allowed values
3. Validates user input before creating issue

**ticket-manage** loads the schema and:
1. Validates each update (new assignee, new labels, etc.)
2. Reports validation errors before attempting update

**ticket-implement** loads the schema and:
1. Understands which properties are relevant to implementation
2. Updates status/estimate as work progresses
3. Auto-detects relevant properties from issue

---

## Repository Customization (Phase II)

Generated Prints can customize their `.kiro/ticket-properties.json`:

**Forge (defaults):**
```json
{
  "defaults": {
    "assignee": "anand-clarivex",
    "estimate": 3
  },
  "allowedValues": {
    "labels": ["bug", "feature", "api", "ui", ...]
  }
}
```

**Print (example customization):**
```json
{
  "defaults": {
    "assignee": "<Print team lead>",
    "estimate": 2
  },
  "allowedValues": {
    "labels": ["bug", "feature", "domain-specific-label"]
  }
}
```

Same skill works in both; just loads different schema.

---

## References

- **Full schema:** `.kiro/ticket-properties.json`
- **Configuration:** `.kiro/ticket-config.json`
- **Used by:** ticket-create, ticket-manage, ticket-implement
- **Protocol:** docs/DEVELOPER_PROTOCOL.md, AGENTS.md
