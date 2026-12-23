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

# Skill: ticket-manage – Update Ticket Properties and Status

**How to ask:**
```
Update ticket #<number>: [assignee to <user>] [label add <label>] [status to <status>] [size <size>] [estimate <points>]
```

**Examples:**
```
Update ticket #456: assignee to alice-clarivex, label add "ready-for-review"
Update ticket #456: status to "In progress", estimate 8
Update ticket #456: label remove "blocked", status to "Done"
```

---

## Overview

The `ticket-manage` skill updates ticket properties without opening GitHub UI. Use it to:
- Change assignee during handoffs
- Add/remove labels for workflow tracking
- Update status (Backlog → Ready → In progress → Blocked → In review → Done)
- Adjust size and estimate based on new information
- Maintain audit trail with status comments

Works identically in Forge and all generated Print repositories.

---

## Workflow

### 1. Parse Update Directives

User provides comma-separated updates:
- `assignee to <user>` – Change assignee
- `label add <label>` – Add one label
- `label remove <label>` – Remove one label
- `status to <status>` – Change board status
- `size <size>` – Update complexity (XS, S, M, L, XL)
- `estimate <points>` – Update story points (1,2,3,5,8,13)

### 2. Validate Each Property

Load `.kiro/ticket-properties.json` to validate:
- Assignee exists in organization
- Labels exist in repository
- Status is valid board value
- Size/Estimate are in allowed range

### 3. Apply Updates

Use `gh issue edit` for GitHub properties:
```powershell
gh issue edit <ISSUE> --assignee <user> --add-label <label> --remove-label <label>
```

For board fields (status, size, estimate), use repository-specific board update (Forge uses `agent-board.ps1`):
```powershell
.\scripts\agent-board.ps1 -Issue <ISSUE> -Status "In progress"
```

### 4. Add Audit Comment

Document who changed what and when:
```
**Agent status: Updated**
- Changed by: <tool/user>
- Assignee: anand-clarivex → alice-clarivex
- Labels: added "ready-for-review"
- Status: Ready → In progress
- Estimate: 3 → 8
- Time: 2026-12-21T13:45:00Z
```

### 5. Report Results

Show user the new state of the ticket.

---

## Examples

### Update 1: Handoff to Team Member

**Input:**
```
Update ticket #456: assignee to alice-clarivex, label add "ready-for-review"
```

**Result:**
- Assignee changed: anand-clarivex → alice-clarivex
- Label added: ready-for-review
- Comment added tracking the change
- alice-clarivex gets notified

### Update 2: Move Through Workflow

**Input:**
```
Update ticket #456: status to "In progress", estimate 8
```

**Result:**
- Status updated: Ready → In progress
- Estimate updated: 3 → 8
- Board card moves to "In progress" column
- Audit comment created

---

## Error Handling

| Error | Action |
|---|---|
| Invalid assignee | Show "User not found. Valid users: ..." |
| Invalid label | Show "Label not found. Valid labels: ..." |
| Invalid status | Show "Status invalid. Valid: Backlog, Ready, In progress, Blocked, In review, Done" |
| Issue not found | Show "Issue #<N> not found in this repository" |
| Unexpected gh error | Show GitHub CLI error message |

---

## Conventions

- Loads `.kiro/ticket-properties.json` for property validation
- Loads `.kiro/ticket-config.json` for board configuration
- Uses shared helper `github-integration.ps1` for update operations
- Follows DEVELOPER_PROTOCOL.md for approvals and comments

---

## Next

After updating a ticket, the developer can:
- Use `ticket-implement` to work on the ticket
- Create PRs with auto-linking via issue number
- Update status to "In review" and "Done" as work progresses
