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

# Ticket Management Skills – Usage Examples

## ticket-properties: Lookup and Validate

**Use ticket-properties to:**
- Discover available properties before creating tickets
- Find valid values for labels, status, size, estimate
- Validate a property value before submitting

### Example 1: Show All Properties

```
Show ticket properties
```

**Response:**
```
Ticket Properties (Forge Repository)

Repository: clarivex-tech/pervaxis-forge
Board: Project 6 (clarivex-tech org)

PROPERTY: assignee (string, default: anand-clarivex)
  Validation: User must exist in organization
  Examples: anand-clarivex, alice-clarivex

PROPERTY: labels (array, default: empty)
  Allowed: bug, feature, api, ui, infra, enhancement, documentation, ...
  Examples: ["bug"], ["feature", "ui", "enhancement"]

PROPERTY: type (enum, default: Story, required: true)
  Allowed: Story, Bug
  Determines: Issue template

PROPERTY: status (enum, default: Backlog)
  Allowed: Backlog, Ready, In progress, Blocked, In review, Done
  Board Column: Yes

PROPERTY: size (enum, default: M)
  Allowed: XS, S, M, L, XL
  Guidance: XS=2h, S=4-8h, M=1d, L=2-3d, XL=4d+

PROPERTY: estimate (number, default: 3)
  Allowed: 1, 2, 3, 5, 8, 13
  Guidance: Story points (1=trivial, 3=moderate, 8=large, 13=epic)
```

### Example 2: Show Valid Values for Labels

```
Show valid values for labels
```

**Response:**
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

### Example 3: Validate a Value

```
Validate property "assignee" with value "alice-clarivex"
```

**Response:**
```
✓ Valid
Assignee "alice-clarivex" is a member of clarivex-tech organization.
```

---

## ticket-create: Create Stories and Bugs

**Use ticket-create to:**
- Create a new Story from a requirement
- Create a Bug report
- Let the system validate properties and check for duplicates before creating

### Example 1: Create a Feature Story

```
Create a GitHub ticket for this requirement: add local port allocation so each vertical enrollment gets a unique local port for testing, making it possible to run multiple prints on the same machine without port conflicts.
```

**Response:**
```
✓ Issue Created: #461 – Add local port allocation

Repository: clarivex-tech/pervaxis-forge
Assignee: anand-clarivex (default)
Labels: (none)
Type: Story
Status: Backlog (default)
Size: M (default)
Estimate: 3 (default)

URL: https://github.com/clarivex-tech/pervaxis-forge/issues/461

Next: Skill will post to project board (project 6).
      Assign to developer or update properties with ticket-manage.
```

### Example 2: Create a Bug with Custom Properties

```
Create a GitHub ticket for this requirement: Launchpad crashes when saving a vertical with very long name (>200 chars). Type: Bug. Labels: bug, ui. Size: S. Estimate: 2.
```

**Response:**
```
✓ Issue Created: #462 – Bug: Launchpad crashes on long vertical name

Repository: clarivex-tech/pervaxis-forge
Assignee: anand-clarivex (default)
Labels: bug, ui
Type: Bug
Status: Backlog (default)
Size: S
Estimate: 2

URL: https://github.com/clarivex-tech/pervaxis-forge/issues/462
```

### Example 3: Create in a Generated Print Repository

(From within a Print repository)

```
Create a GitHub ticket for this requirement: add OpenTelemetry tracing to all service handlers
```

**Response:**
```
✓ Issue Created: #5 – Add OpenTelemetry tracing

Repository: clarivex-studio/loanlytic-bff (detected)
Assignee: (Print default)
Labels: (Print default)
Type: Story
Status: Backlog
Size: M
Estimate: 3

URL: https://github.com/clarivex-studio/loanlytic-bff/issues/5
```

---

## ticket-manage: Update Properties and Status

**Use ticket-manage to:**
- Change assignee during handoffs
- Add/remove labels for workflow
- Move through status workflow (Ready → In progress → In review → Done)
- Adjust size or estimate based on new information

### Example 1: Handoff and Mark Ready

```
Update ticket #461: assignee to alice-clarivex, label add "ready-for-review", status to "Ready"
```

**Response:**
```
✓ Ticket Updated: #461

Changes:
- Assignee: anand-clarivex → alice-clarivex
- Labels: added "ready-for-review"
- Status: Backlog → Ready

Audit Comment: Added to issue with timestamp and change summary.
Notification: alice-clarivex will be notified of assignment.
```

### Example 2: Move to In Progress with Updated Estimate

```
Update ticket #461: status to "In progress", estimate 5
```

**Response:**
```
✓ Ticket Updated: #461

Changes:
- Status: Ready → In progress
- Estimate: 3 → 5

Board Card: Moved to "In progress" column with estimate 5.
```

### Example 3: Block and Document

```
Update ticket #461: status to "Blocked", label add "waiting-for-decision"
```

**Response:**
```
✓ Ticket Updated: #461

Changes:
- Status: In progress → Blocked
- Labels: added "waiting-for-decision"

Next: Post a comment on the issue explaining the blocker.
      Owner will respond when ready to unblock.
```

---

## ticket-implement: Implement End-to-End

**Use ticket-implement to:**
- Implement a ticket from start to finish
- Create PR, run tests, and link automatically
- Get explicit approval before merge

### Example 1: Implement in Forge (Interactive)

```
Implement ticket #461
```

**Flow:**

1. **Understand Phase**
   - Fetches issue #461
   - Reads DEVELOPER_PROTOCOL.md requirements
   - Proposes plan: "Will add port allocation logic, 3 files, 2 tests"

2. **Approval Gate**
   - Posts "Started" status comment
   - Waits for user to reply "Approved" or similar

3. **Implementation Phase**
   - Creates feature/461 from develop
   - Implements: `feat(api): add local port allocation`
   - Commits: `test(api): verify unique port assignment`
   - Runs build/test: `dotnet build; dotnet test` → ✓ All pass

4. **PR Phase**
   - Creates PR #462 with title "#461 - Add local port allocation"
   - Body includes: `Closes #461`
   - Posts "In review" status comment

5. **Review Gate**
   - Stops and waits for owner to review
   - Posts: "PR ready for review: https://github.com/.../pull/462"

**Result:** Issue #461 implemented, PR created, waiting for owner review and merge.

### Example 2: Implement with AUTO_APPROVE (Autonomous)

```
AUTO_APPROVE=true
Implement ticket #462
```

**Flow:**

1. **Understand Phase** – Same as above
2. **Auto-Approval** – Skips user gate, proceeds immediately
3. **Implementation Phase** – Same as above
4. **PR Phase** – Same as above
5. **Auto-Merge** – Waits for checks to pass, then merges
6. **Done** – Updates board to "Done", posts final status comment

**Result:** Issue #462 auto-implemented and merged (requires blanket approval).

### Example 3: Implement in Print Repository

(From within a Print repository)

```
Implement ticket #5
```

**Flow:**

1. **Detect Context** – Detects repository is `clarivex-studio/loanlytic-bff`
2. **Read Issue** – Fetches issue #5 from Print repo
3. **Plan** – Proposes implementation in Print
4. **Create Branch** – feature/5 from develop
5. **Implement** – Follows Print's CLAUDE.md (C# conventions, structure)
6. **Verify** – Runs Print-specific build/test: `dotnet build; dotnet test`
7. **PR** – Creates PR in Print repository (not Forge!)
8. **Merge** – Updates Print's board (if one exists)

**Result:** Issue #5 implemented in Print repo, PR merged, board updated.

---

## Combined Workflow Example

**Scenario:** Complete ticket lifecycle in Forge

### Step 1: Create the Ticket

```
Create a GitHub ticket for this requirement: add tenant isolation to the API so each vertical's data is securely isolated, including tests and documentation. Labels: feature, api. Assign to anand-clarivex. Estimate 8.
```

**Result:** Issue #465 created in Backlog

### Step 2: Review and Assign

(Next morning, owner reviews)

```
Update ticket #465: assignee to alice-clarivex, label add "ready-for-review", status to "Ready"
```

**Result:** Issue #465 moved to Ready, assigned to alice-clarivex

### Step 3: Developer Implements

```
Implement ticket #465
```

**Flow:**
- alice-clarivex gets notified
- alice-clarivex: "Implement ticket #465"
- System proposes plan, posts "Started"
- alice-clarivex: "Approved"
- System creates feature/465, implements changes
- Runs all tests → ✓ Pass
- Creates PR #466 → "#465 - Add tenant isolation"
- Posts "In review"

### Step 4: Owner Reviews and Merges

(Owner reviews PR in GitHub)

- All checks pass ✓
- Owner: "Looks good"
- System: `gh pr merge #466 --merge`
- Updates board: status → Done
- Posts "Done" comment

**Result:** Ticket #465 complete, implemented, tested, merged

---

## Error Scenarios

### Duplicate Issue Found

**Input:**
```
Create a GitHub ticket for this requirement: add caching to API
```

**Response:**
```
⚠ Duplicate Issue Detected

Similar issue already exists:
  #411 – Add Redis caching layer
  Created: 2026-12-15
  Status: In progress
  Assignee: alice-clarivex

Action: Link to existing issue #411 instead of creating duplicate?
```

### Invalid Property

**Input:**
```
Update ticket #465: assignee to unknown-user
```

**Response:**
```
✗ Invalid Property

Assignee "unknown-user" not found in organization.

Valid assignees in clarivex-tech:
- anand-clarivex
- alice-clarivex
- bob-clarivex

Please use a valid assignee and try again.
```

### Secret Detected

**Input:**
```
Create a GitHub ticket for this requirement: add API key management endpoint that stores keys like "AKIA2G5D7JXYZ1234567890" for secure rotation
```

**Response:**
```
✗ Security Violation

Requirement contains what appears to be an AWS access key.

Sensitive information detected: AKIA2G5D7JXYZ1234567890

Action: Remove all secrets and try again.
        Secrets should never be in tickets (they're public GitHub issues).
        Use Secrets Manager or user secrets instead.
```

---

## Tips & Best Practices

1. **Always use ticket-properties first** – Understand available properties before creating
2. **Provide context in requirements** – Detailed requirements create better tickets
3. **Use labels for workflow** – Consistent labels help team coordination
4. **Update status as you go** – Keep the board current so everyone knows progress
5. **Link related tickets** – If a ticket mentions another issue, add a comment linking it
6. **Estimate conservatively** – Better to overestimate than surprise with delays
7. **For AUTO_APPROVE=true, ensure blanket approval first** – It auto-merges! Get explicit approval before enabling it

---

## Next Steps

After mastering these skills:
- Create tickets for work items
- Use ticket-manage to track progress
- Use ticket-implement to execute end-to-end
- Track team velocity using estimates and actuals
- Identify bottlenecks from status history
