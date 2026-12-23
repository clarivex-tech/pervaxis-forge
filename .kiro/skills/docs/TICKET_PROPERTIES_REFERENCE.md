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

# Ticket Properties – Complete Reference

This is the definitive reference for all ticket properties supported across Forge and all generated Prints.

---

## Properties Quick Reference

| Property | Type | Default | Required | Used In | Notes |
|---|---|---|---|---|---|
| **assignee** | string | anand-clarivex | No | create, manage | GitHub organization member |
| **labels** | array | [] | No | create, manage | Repository label list |
| **type** | enum | Story | Yes | create | Story or Bug; determines template |
| **status** | enum | Backlog | No | manage, implement | Board column (Forge only) |
| **size** | enum | M | No | manage | XS=2h, S=4-8h, M=1d, L=2-3d, XL=4d+ |
| **estimate** | number | 3 | No | manage | Fibonacci: 1,2,3,5,8,13 |
| **priority** | enum | null | No | manage | Urgent, High, Medium, Low |
| **linkedPullRequest** | string | null | No | implement | Auto-linked via issue number |

---

## Detailed Property Specifications

### assignee
**Type:** String (GitHub username or email)
**Default:** `anand-clarivex` (Forge); repository-specific for Prints
**Validation:** User must be member of GitHub organization
**Examples:** `anand-clarivex`, `alice-clarivex`, `bob@clarivex.tech`
**Usage:**
```
Create a GitHub ticket for this requirement: ... assign to alice-clarivex
Update ticket #461: assignee to alice-clarivex
```

### labels
**Type:** Array of strings
**Default:** Empty array `[]`
**Validation:** Each label must exist in repository
**Repository Labels (Forge):**
- `bug` – Defect
- `enhancement` – New feature or improvement
- `documentation` – Docs update
- `api` – API component
- `ui` – UI/frontend component
- `infra` – Infrastructure/DevOps
- `apex-compat` – Apex compatibility
- `good first issue` – Good for newcomers
- `help wanted` – Extra attention needed
- `question` – Further information needed
- `needs-owner-approval` – Requires owner review
- `epic` – Large goal with multiple issues

**Examples:**
```
Create a GitHub ticket for this requirement: ... labels: feature, ui
Update ticket #461: label add "ready-for-review"
Update ticket #461: label remove "blocked"
```

### type
**Type:** Enum
**Default:** `Story`
**Allowed Values:** `Story`, `Bug`
**Purpose:** Determines which issue template is used
**Story:** Feature request, improvement, task, infrastructure change
**Bug:** Defect, broken functionality, regression

**Story Template (.github/ISSUE_TEMPLATE/story.yml):**
- Why: Problem/goal statement
- What to do: List of changes
- Done when: Observable acceptance criteria
- Links and dependencies: Related specs/issues
- Needs the owner's attention?: Approval checkpoints

**Bug Template (.github/ISSUE_TEMPLATE/bug.yml):**
- What should happen: Expected behavior
- What happens instead: Actual behavior + error
- Steps to reproduce: Step-by-step instructions
- Where: Affected component/environment
- Notes: Screenshots, related links, attempts

**Example:**
```
Create a GitHub ticket for this requirement: add caching  # type: Story (default)
Create a GitHub ticket for this requirement: Launchpad crashes type: Bug
```

### status
**Type:** Enum
**Default:** `Backlog`
**Allowed Values:**
- `Backlog` – Not yet scheduled
- `Ready` – Approved, waiting for implementation
- `In progress` – Active development
- `Blocked` – Waiting on external dependency
- `In review` – PR open, awaiting review
- `Done` – Merged, complete

**Board Integration (Forge Project 6):**
- Status is a board column
- Updated via `agent-board.ps1` or `ticket-manage` skill
- Workflow: Backlog → Ready → In progress → Blocked → In review → Done

**Example:**
```
Update ticket #461: status to "In progress"
Update ticket #461: status to "Blocked"
```

### size
**Type:** Enum
**Default:** `M`
**Allowed Values:** `XS`, `S`, `M`, `L`, `XL`
**Meaning:** Complexity/effort estimate

| Size | Hours | Example |
|---|---|---|
| **XS** | 1-2h | Typo fix, comment update, simple validation |
| **S** | 4-8h | Small feature, single endpoint, simple fix |
| **M** | 1 day | Moderate feature, service layer, tests |
| **L** | 2-3 days | Large feature, refactor, multiple components |
| **XL** | 4+ days | Epic, should probably be split |

**Board Integration (Forge Project 6):**
- Size is a board field
- Updated via `agent-board.ps1 -Size` or `ticket-manage` skill

**Example:**
```
Update ticket #461: size S
Update ticket #461: size L
```

### estimate
**Type:** Number (Fibonacci scale)
**Default:** `3`
**Allowed Values:** `1`, `2`, `3`, `5`, `8`, `13`
**Purpose:** Story points for planning and velocity tracking
**Fibonacci Rationale:** Reflects uncertainty (larger tasks are harder to estimate accurately)

| Points | Hours | Meaning |
|---|---|---|
| **1** | 1-2h | Trivial |
| **2** | 4-8h | Small |
| **3** | 1 day | Moderate |
| **5** | 2-3 days | Large |
| **8** | 5+ days | Very large |
| **13** | 1+ week | Epic (should split) |

**Board Integration (Forge Project 6):**
- Estimate is a board field (number type)
- Updated via `agent-board.ps1 -Estimate` or `ticket-manage` skill

**Example:**
```
Create a GitHub ticket for this requirement: ... estimate 5
Update ticket #461: estimate 8
```

### priority
**Type:** Enum
**Default:** `null` (not set)
**Allowed Values:** `Urgent`, `High`, `Medium`, `Low`
**Integration:** Organization-level field (not board-specific)
**When to use:**
- Set only if issue has no priority yet (never override existing)
- Used for roadmap and sprint planning

| Priority | Meaning | Response Time |
|---|---|---|
| **Urgent** | Production outage, critical blocker | Immediate |
| **High** | Important, blocking other work | Today |
| **Medium** | Normal priority, standard queue | This week |
| **Low** | Nice-to-have, can be deferred | Next quarter |

**Example:**
```
Update ticket #461: priority High
```

### linkedPullRequest
**Type:** String (URL or issue number)
**Default:** `null`
**Purpose:** Link implementation PR back to ticket
**Auto-linking:** Automatic when:
1. Branch name contains issue number: `feature/461`
2. PR title contains issue number: `#461 - ...`
3. PR body contains: `Closes #461`

**Manual linking:** Comment on issue with PR URL or reference

**Example:**
```
# Auto-linked via branch + PR title + "Closes #461" in PR body
Implement ticket #461
# → Creates feature/461, PR #462 "#461 - Add caching", auto-links

# Manual link (comment on issue):
PR: https://github.com/clarivex-tech/pervaxis-forge/pull/462
```

---

## Property Validation Rules

### assignee
- ✗ User not in organization → Error
- ✗ User not in GitHub → Error
- ✓ Valid GitHub username → OK
- ✓ Valid email address → OK

### labels
- ✗ Label doesn't exist in repo → Error
- ✗ Typo in label name → Error
- ✓ Exact label match → OK
- ✓ Multiple valid labels → OK

### type
- ✗ Not Story or Bug → Error
- ✗ Case sensitive: "story" (lowercase) → Error
- ✓ Story (capital S) → OK
- ✓ Bug (capital B) → OK

### status
- ✗ Invalid board status → Error
- ✗ Case sensitive: "in progress" (lowercase) → Error
- ✓ Exact status match → OK

### size
- ✗ Not in XS/S/M/L/XL → Error
- ✗ Case sensitive: "m" (lowercase) → Error
- ✓ Exact size match → OK

### estimate
- ✗ Not a Fibonacci number → Error
- ✗ Values like 4, 6, 7, 9, 10, 12 → Error
- ✓ 1, 2, 3, 5, 8, 13 → OK

### priority
- ✗ Not Urgent/High/Medium/Low → Error
- ✗ Case sensitive: "high" (lowercase) → Error
- ✓ Exact priority match → OK

---

## Common Patterns

### Create a Story (Full Example)
```
Create a GitHub ticket for this requirement:
- Requirement: Add Redis caching to reduce API latency
- Assignee: alice-clarivex
- Labels: feature, api, enhancement
- Type: Story
- Size: M
- Estimate: 5
```

### Create a Bug (Full Example)
```
Create a GitHub ticket for this requirement:
- Requirement: Launchpad crashes when saving very long vertical name
- Type: Bug
- Size: S
- Estimate: 2
```

### Update Multiple Properties
```
Update ticket #461: assignee to alice-clarivex, label add "ready-for-review", status to "Ready", estimate 8
```

### Implement a Ticket
```
Implement ticket #461
# → Automatically handles: branch creation, commits, tests, PR creation, linking
```

---

## Troubleshooting

| Problem | Solution |
|---|---|
| "Assignee not found" | Check GitHub organization members; use exact username |
| "Invalid label" | List available labels: `Show valid values for labels` |
| "Invalid status" | Use exact status: Backlog, Ready, In progress, Blocked, In review, Done |
| "Invalid estimate" | Use Fibonacci: 1, 2, 3, 5, 8, 13 |
| "Secret detected" | Remove tokens, keys, passwords from ticket content |

---

## References

- **Configuration:** `.kiro/ticket-config.json`, `.kiro/ticket-properties.json`
- **Skills:** `ticket-properties.md`, `ticket-create.md`, `ticket-manage.md`, `ticket-implement.md`
- **Examples:** `.kiro/skills/docs/USAGE_EXAMPLES.md`
- **Architecture:** `.kiro/skills/docs/TICKET_ARCHITECTURE.md`
