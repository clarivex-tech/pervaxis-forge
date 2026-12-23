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

# Skill: ticket-implement – Implement, Test, PR, and Link

**How to ask:**
```
Implement ticket #<number>
```

**Example:**
```
Implement ticket #456
```

Or with auto-approval (agent runs end-to-end):

```
AUTO_APPROVE=true
Implement ticket #456
```

---

## Overview

The `ticket-implement` skill is the heavyweight orchestrator: it reads ticket requirements, implements changes, runs tests, creates a PR, and links everything back. It follows DEVELOPER_PROTOCOL.md end-to-end.

**Works identically in:**
- Forge repository
- Generated Print repositories
- Any repository with `.kiro/ticket-config.json` and `.kiro/ticket-properties.json`

---

## Mandatory Workflow (DEVELOPER_PROTOCOL.md)

This skill implements the full protocol. Read `docs/DEVELOPER_PROTOCOL.md` before starting.

### Phase 0: Understand

1. **Read the issue:**
   ```powershell
   gh issue view <ISSUE> --json number,title,body,labels,comments
   ```

2. **Understand business context** – What problem does this solve? For whom?

3. **Read linked specs** – Find docs/ references in issue body and read them

4. **Read Print-specific guide** – Load repository's CLAUDE.md or equivalent

5. **Parse acceptance criteria** – Convert "Done when" lines into testable assertions

### Phase 1: Plan & Get Approval

1. **Propose the plan:**
   - Files to create/modify
   - Tests to add
   - Risks and mitigations
   - How each acceptance criterion will be verified

2. **Post "Started" status comment** on issue (or continue with AUTO_APPROVE=true)

3. **Wait for approval** (or proceed per protocol rules)

### Phase 2: Create Feature Branch

1. **Update develop:**
   ```powershell
   git switch develop
   git pull origin develop
   ```

2. **Create feature branch:**
   ```powershell
   git switch -c feature/<ISSUE>
   ```

### Phase 3: Implement

1. **Follow conventions:**
   - Read repository's AGENTS.md, CLAUDE.md, style guides
   - Reuse existing patterns and abstractions
   - Add or update tests with every change
   - Never delete, skip, or weaken tests
   - No unrelated refactors

2. **Make small commits:**
   ```
   type(scope): summary
   ```
   Examples: `feat(api): add caching`, `test(ui): verify cache invalidation`

3. **Commit frequently** – One logical change per commit

### Phase 4: Verify

1. **Detect affected Print(s):**
   ```powershell
   . .kiro/skills/_shared/detect-print-context.ps1
   $context = Detect-PrintContext
   # Returns: print type, tech stack, build commands
   ```

2. **Run build/lint/test for affected Print:**
   - **API:** `dotnet build; dotnet test --filter "Category!=Integration"`
   - **Launchpad:** `npm ci; npx nx lint; npx nx test; npx nx build`
   - **Infra:** `npm ci; npm test; npx cdk synth`
   - etc.

3. **Report actual results** – Never claim pass unless executed
   - Build: ✓ or ✗
   - Tests: N passed, M failed
   - Coverage: X%
   - Lint: ✓ or issues

4. **If tests fail:** Fix them. Never weaken tests to get green.

### Phase 5: Pull Request

1. **Create PR:**
   ```powershell
   gh pr create --base develop --title "#<ISSUE> - Short description" --body-file <file>
   ```

2. **Body must include:** `Closes #<ISSUE>` for auto-linking

3. **Post "In review" status comment**

### Phase 6: Approval & Merge

**For AUTO_APPROVE=false:**
- Stop here. Owner merges.

**For AUTO_APPROVE=true (with blanket approval only):**
1. Wait for all checks: `gh pr checks <PR> --watch`
2. When checks pass, merge: `gh pr merge <PR> --merge --delete-branch`
3. Update board: `agent-board.ps1 -Issue <ISSUE> -Status Done`
4. Post "Done" status comment

**Never auto-merge.** Always require explicit human approval before merge (even with AUTO_APPROVE=true).

### Phase 7: Blocked Scenario

If blocked (need clarification, decision, etc.):

1. **Commit work in progress:**
   ```powershell
   git add .
   git commit -m "wip(issue): investigation"
   ```

2. **Push and post Blocked comment:**
   ```powershell
   git push -u origin feature/<ISSUE>
   # Post comment with question, options, recommendation
   ```

3. **Update board:** `agent-board.ps1 -Issue <ISSUE> -Status Blocked`

4. **End session.** Owner responds; next session resumes from pushed branch.

---

## Status Comments

Post one comment per stage using template:

```markdown
**Agent status: <Started | In review | Blocked | Done>**
- Mode: AUTO_APPROVE=<true|false>, tool: <Kiro>
- Summary: <what was planned or delivered>
- Decisions made: <questions and choices>
- Checks: <actual build, lint, test results>
- PR: <link, or none>
- Blocked on: <if Blocked>
- Follow-ups: <new issues found>
```

---

## Approval Gates (DEVELOPER_PROTOCOL.md Section 8)

**Stop before proceeding without explicit approval:**
- AWS changes (deploys, resources, IAM)
- Authentication or authorization changes
- Secrets or credentials changes
- Database schema changes or migrations
- `.github/workflows` changes
- Adding/removing/upgrading dependencies
- Deleting resources you didn't create
- Disabling or weakening any test

If your ticket touches any of these, it's **Blocked** (not auto-approvable).

---

## Implementation Safety

### Preserve Unrelated Changes
- Don't overwrite someone else's uncommitted work
- If repository state is unclean, stop and ask

### Never Weaken Tests
- If a test fails, fix it—don't skip or delete it
- Add new tests for new features
- Maintain or increase coverage

### No Secrets in Code
- Validate no tokens, keys, passwords, PII before committing
- Use helper: `Test-ContainsSecret` from `github-integration.ps1`

---

## Examples

### Example 1: Small API Feature (Forge)

**Input:**
```
Implement ticket #456
```

**Flow:**

1. Read issue #456: "Add caching support to API"
2. Plan: "Will add Redis integration, 3 files, 2 tests"
3. Post "Started" comment (waiting for approval, or AUTO_APPROVE continues)
4. Create feature/456 from develop
5. Implement:
   - `feat(api): add redis caching layer`
   - `test(api): verify cache hit/miss scenarios`
   - `docs(api): update README with caching config`
6. Run: `cd pervaxis-forge-api; dotnet build; dotnet test --filter "Category!=Integration"` → ✓ All pass
7. Create PR with title "#456 - Add caching support" and body `Closes #456`
8. Post "In review" comment
9. Wait for checks to pass
10. Merge (with explicit approval)
11. Post "Done" comment, update board

**Result:** Issue #456 implemented, tested, merged, linked in PR, board updated

### Example 2: UI Feature in Generated Print

**Input (from Print repo):**
```
AUTO_APPROVE=true
Implement ticket #3
```

**Flow:**

1. Detect context: Repository is `clarivex-studio/loanlytic-ui` (Angular app)
2. Read issue #3: "Add data export feature"
3. Plan & post "Started"
4. Create feature/3
5. Implement in Angular (follow Print's CLAUDE.md)
6. Run: `npm ci; npx nx lint; npx nx test; npx nx build` → ✓ All pass
7. Create PR, post "In review"
8. Checks pass automatically
9. Merge: `gh pr merge <PR> --merge --delete-branch`
10. Update board (Print-specific), post "Done"

**Result:** Issue #3 auto-implemented and merged

---

## Conventions

- **Branch:** `feature/<ISSUE>`
- **Commits:** `type(scope): summary`
- **PR title:** `#<ISSUE> - Short description`
- **PR body:** Must include `Closes #<ISSUE>`
- **Status comments:** Follow protocol template
- **Build/test:** Use commands from `.kiro/ticket-config.json`
- **Approval:** Always explicit before merge (never auto-merge)

---

## Shared Helpers

This skill uses:

- **detect-print-context.ps1** – Identify repo, tech stack, build commands
- **github-integration.ps1** – Create/update issues, PRs, comments
- **git-helpers.ps1** – Branch, commit, push operations
- **docs/DEVELOPER_PROTOCOL.md** – Mandatory process
- **AGENTS.md** – Rules and standards
- **.kiro/ticket-config.json** – Repository configuration

---

## Next

After implementing a ticket:
- Developer reviews work
- Owner reviews and merges PR
- Ticket moves to Done
- Next ticket ready to implement
