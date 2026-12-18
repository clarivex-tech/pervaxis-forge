# Pervaxis Forge – Developer Execution Protocol

**Version:** 1.2
**Repository:** `clarivex-tech/pervaxis-forge`
**Project Board:** https://github.com/orgs/clarivex-tech/projects/6

This protocol is mandatory for all developers and AI coding agents working on Pervaxis Forge.

The objective is to ensure every implementation is aligned with business requirements, existing architecture, repository standards, and engineering quality expectations.

The GitHub Issue Number is the single identifier used throughout the development lifecycle. Do not introduce a separate Story Number.

Throughout this document, `<ISSUE>` stands for the GitHub Issue Number the task owner gives you (for example `288`).

---

## How to start (for developers)

Open a new AI assistant session in the repository and send this as the first message, replacing `<ISSUE>` and choosing
`AUTO_APPROVE=false` (you approve each gate) or `AUTO_APPROVE=true` (the agent runs the issue end to end):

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

To work through the **Ready** column without anyone at the keyboard, run `scripts/run-next-ticket.ps1` instead (section 12).
It picks the highest-priority Ready issue, starts a fresh headless agent session with `AUTO_APPROVE=true`, and repeats.

---

## 0. Approval mode

The prompt sets `AUTO_APPROVE`. If it is missing or unclear, treat it as `false`.

**`AUTO_APPROVE=false` (interactive).** Every gate in this protocol stops and waits for the task owner. Ask instead of
assuming. The owner merges.

**`AUTO_APPROVE=true` (autonomous).** No human is watching. Work on this one issue only, then end the session.
Wherever this protocol says to ask the task owner, wait for approval or get guidance, apply the rules below instead.

1. **Step 1 approval gate:** post the plan as the **Started** status comment (section 0.2), then continue without
   waiting.
2. **Questions:** if the issue, the linked specs, `AGENTS.md`, the developer guide or the existing code give a clear
   answer, choose your recommended option, record it under **Decisions made**, and continue. If they do not, the issue
   is Blocked.
3. **Section 8 checkpoints are never auto-approved.** If the issue needs any of them (AWS, authentication or
   authorization, secrets, database migrations, `.github/workflows`, dependencies, deleting what you did not create,
   weakening a check), the issue is Blocked.
4. **Also Blocked when:** a "Depends on" issue is not Done; an acceptance criterion cannot be met; checks still fail
   after two fix attempts; instructions conflict (section 9); the board cannot be updated; or you are not confident.
5. **Merge:** after the PR is open, wait for its checks (`gh pr checks <PR> --watch`). When every check passes, or no
   check runs for the changed paths and your own verification passed, merge it into `develop` with
   `gh pr merge <PR> --merge --delete-branch`, then move the card to **Done**. The owner accepts that merging to
   `develop` deploys (see `docs/DEVELOPER_GUIDE.md` section 3). Never merge with a failing check, never merge into
   `main`, and never approve your own PR.

### 0.1 Blocked

1. Commit work in progress to `feature/<ISSUE>` and push it. Do not open a PR.
2. Post the **Blocked** status comment: the exact question, the options you considered, and your recommendation.
3. Move the card to **Blocked** (`scripts/agent-board.ps1 -Issue <ISSUE> -Status Blocked`) and end the session.

The owner answers in the issue and moves the card back to **Ready**. The next run resumes from the pushed branch and
the comments.

### 0.2 Status comments (both modes, every issue)

Post one comment on the issue per stage: **Started** (with the plan), then **Blocked** or **Done** (or **In review** when
`AUTO_APPROVE=false`). Do not post a running stream. Use this template:

```markdown
**Agent status: <Started | Blocked | In review | Done>**
- Mode: AUTO_APPROVE=<true|false>, tool: <AI tool>
- Summary: <what was planned or delivered>
- Decisions made: <question -> choice -> why, or none>
- Checks: <build, lint, tests and their results>
- PR: <link, or none>
- Blocked on: <question, options, recommendation> (Blocked only)
- Follow-ups: <new issues, or none>
```

### 0.3 Board updates

The board is project 6. Status values: Backlog, Ready, In progress, Blocked, In review, Done. **Priority** is the
organization's issue field (Urgent, High, Medium, Low), not a board column. **Estimate** is a board number field. Use
the helper rather than looking up IDs yourself:

```powershell
.\scripts\agent-board.ps1 -Issue <ISSUE> -Status "In progress"
.\scripts\agent-board.ps1 -Issue <ISSUE> -Priority High     # only if the issue has no Priority yet
.\scripts\agent-board.ps1 -Issue <ISSUE> -Estimate 3
.\scripts\agent-board.ps1 -Issue <ISSUE> -Size M             # XS, S, M, L, XL
.\scripts\agent-board.ps1 -Issue <ISSUE> -Show
```

From a bash shell, run it exactly as `powershell -NoProfile -File scripts/agent-board.ps1 -Issue <ISSUE> -Status Blocked`
(the autonomous loop allows only that form). In autonomous runs the agent may use `gh`, `git`, `dotnet`, `npm`, `npx`,
`node`, `python` and read-only shell commands; AWS and CDK commands, pushes to `develop` or `main`, and force pushes are
refused (`scripts/agent-loop.json`).

Move the card to **In progress** when you start, to **In review** when the PR is open, and to **Done** after an
autonomous merge (or **Blocked**, section 0.1).

---

## 1. Task Identification

The task owner will provide:

- **GitHub Issue:** `#<ISSUE>`

Never assume or invent an issue number. If it is missing, ask the task owner.

Use the GitHub Issue Number consistently throughout the development lifecycle.

### Naming conventions

- **Branch:** `feature/<ISSUE>`
- **Commit:** `type(scope): summary`
- **PR title:** `#<ISSUE> - Short description`
- **PR description:** Include `Closes #<ISSUE>`.

Do not introduce additional story identifiers or tracking numbers.

---

## 2. Step 0 – Understand Before Coding

**Do not modify any code at this stage.**

### 2.1 Understand Repository Instructions

Read:

1. `AGENTS.md`
2. `docs/DEVELOPER_GUIDE.md`

Read all relevant folder-specific instructions for the areas potentially affected by the issue:

- `pervaxis-forge-api/CLAUDE.md`
- `pervaxis-forge-launchpad/CLAUDE.md`
- `pervaxis-forge-infra/README.md`

Identify and follow any additional instructions in affected folders.

Do not defer reading relevant folder documentation until implementation.

### 2.2 Understand the GitHub Issue

Read the assigned GitHub issue and all its comments:

`gh issue view <ISSUE> --repo clarivex-tech/pervaxis-forge --comments`

Then:

1. Read every specification under `docs/` referenced by the issue.
2. Understand the problem statement and business context.
3. Identify expected functionality and acceptance criteria.
4. Check all dependencies marked as "Depends on".
5. Verify that dependent issues are completed.
6. Review related existing implementations where necessary.
7. Understand the current implementation before proposing changes.

If commands cannot be executed or required information is unavailable, ask the task owner to provide it.

### 2.3 Story Understanding and Architecture Alignment

Before preparing the implementation plan, demonstrate your understanding of the issue.

**Business Understanding**

- What business problem does this issue solve?
- Why is this functionality needed?
- What is the expected business outcome?

**Functional Understanding**

- What functionality needs to be implemented?
- What are the expected inputs, outputs, and behaviors?
- What acceptance criteria must be satisfied?
- What are the relevant edge cases and failure scenarios?

**Architecture Understanding**

- Which existing Pervaxis capabilities, modules, services, or components are relevant?
- How does this issue fit into the existing Pervaxis architecture?
- Which existing implementations or patterns should be reused?
- Are there architectural gaps or missing capabilities?

**Implementation Boundaries**

- What is explicitly included in the issue?
- What is outside the issue's scope?
- Are there assumptions that require clarification?

Do not invent requirements or make assumptions when the issue is ambiguous. Ask the task owner for clarification.

---

## 3. Step 1 – Prepare the Implementation Plan

Based on the business understanding and architecture analysis, provide a concise implementation plan.

Include:

1. **Business Understanding:** Your interpretation of the problem and expected outcome.
2. **Technical Approach:** How the implementation will satisfy the requirements.
3. **Architecture Alignment:** Existing Pervaxis capabilities and patterns to reuse.
4. **Files:** Exact files expected to be created or modified.
5. **Tests:** New or existing tests that need to be added or updated.
6. **Acceptance Criteria Mapping:** Map each acceptance criterion to the proposed implementation and corresponding verification or tests.
7. **Dependencies:** Existing and potentially new dependencies.
8. **Risks:** Technical, architectural, security, and operational risks.
9. **Owner Approval:** Anything requiring explicit approval under `AGENTS.md`.

Identify gaps between the business requirements and existing Pervaxis capabilities.

Do not expand the issue scope to address unrelated architectural gaps. Document them as follow-up items.

### Approval Gate

Present the plan to the task owner and wait for explicit approval.

Do not modify code, configuration, infrastructure, or other project files until approval is received.

With `AUTO_APPROVE=true`, post the plan as the **Started** status comment and continue (section 0).

---

## 4. Step 2 – Create the Feature Branch

Always start from an up-to-date `develop` branch.

```bash
git switch develop
git pull origin develop
git switch -c feature/<ISSUE>
```

Replace `<ISSUE>` with the assigned GitHub Issue Number.

Rules:

- Never commit directly to `develop` or `main`.
- Never work directly on another developer's feature branch without authorization.
- Use the GitHub Issue Number as the branch identifier.
- If the branch already exists, verify its ownership and status before proceeding. Never overwrite another developer's work.

---

## 5. Step 3 – Implement in Small, Controlled Steps

Follow all coding standards and architectural conventions defined in:

- `AGENTS.md`
- `docs/DEVELOPER_GUIDE.md`
- Relevant folder-specific instructions.

Mandatory rules:

1. Stay strictly within the approved issue scope.
2. Follow existing architectural patterns and conventions.
3. Reuse existing Pervaxis capabilities before introducing new implementations.
4. Avoid unnecessary abstractions, duplication, and refactoring.
5. Implement incrementally rather than making large, unrelated changes.
6. Add or update tests alongside every implementation change.
7. Never delete, skip, bypass, or weaken existing tests.
8. Do not run Prettier across entire files; format only relevant changes.
9. Never introduce secrets, tokens, personal email addresses, or AWS account IDs into source code, logs, or commits.
10. Record unrelated findings as separate follow-up issues instead of expanding the current scope.
11. Maintain consistency with existing naming, error handling, logging, validation, and dependency injection patterns.

### Commit Standards

Use small, meaningful commits following:

`type(scope): summary`

Examples:

- `feat(api): add tenant provisioning endpoint`
- `fix(launchpad): correct onboarding validation`
- `test(api): add provisioning service tests`
- `docs(forge): update developer guide`

Reference the GitHub Issue in the PR rather than introducing additional identifiers into every commit.

---

## 6. Step 4 – Build, Test and Verify

Run all applicable verification commands for every project modified.

Refer to `AGENTS.md` under the Commands section for authoritative commands.

Verify:

- Build
- Lint
- Unit tests
- Integration tests, where applicable
- Additional project-specific checks

Requirements:

1. Report actual command results.
2. Show relevant success/failure summary lines.
3. Clearly identify anything that could not be executed or verified.
4. Review all changes using:

   `git diff origin/develop`

5. Remove unrelated changes, temporary files, debug code, and accidental artifacts.
6. Never claim a check passed unless it was actually executed successfully.
7. Never suppress failures or modify tests simply to achieve a green build.
8. Verify that every acceptance criterion is satisfied.
9. Identify pre-existing failures separately from failures introduced by the current implementation.

If the implementation does not satisfy an acceptance criterion, explain why and obtain owner guidance rather than silently treating the issue as complete.

---

## 7. Step 5 – Pull Request

After implementation and verification:

1. Push the feature branch.
2. Create a pull request targeting `develop`, never `main`.
3. Use the repository PR template.
4. Include `Closes #<ISSUE>` in the PR description.
5. Use a descriptive PR title containing the issue number.

Example:

**PR Title:**

`#<ISSUE> - Add dynamic local port allocation`

The PR must clearly communicate:

- GitHub Issue Number.
- Business problem addressed.
- What changed and why.
- Key implementation details.
- Acceptance criteria satisfied.
- Tests and verification results.
- Known risks or limitations.
- Follow-up issues identified during implementation.

With `AUTO_APPROVE=false`, do not merge the PR; the owner reviews and merges. With `AUTO_APPROVE=true`, merge it into
`develop` only under the conditions in section 0, rule 5.

Never approve your own PR, never merge with a failing check, and never merge into `main`.

---

## 8. Mandatory Owner Approval Checkpoints

Stop and obtain explicit approval from the task owner before:

- Modifying AWS resources or infrastructure.
- Changing authentication or authorization.
- Accessing, modifying, or introducing secrets.
- Making database schema changes or migrations.
- Modifying `.github/workflows`.
- Adding, removing, or upgrading dependencies.
- Deleting resources or files that are not owned by the current task.
- Disabling, bypassing, or weakening any quality check.

These approval requirements apply even if the change appears necessary to complete the issue.

Include these approval requirements in the initial implementation plan.

Do not proceed with the affected changes until approval is received.

With `AUTO_APPROVE=true` these checkpoints are never approved automatically: the issue is Blocked (section 0.1).

---

## 9. Repository Instruction Conflicts

Repository instructions and existing conventions must be respected.

If this protocol conflicts with:

- `AGENTS.md`
- `docs/DEVELOPER_GUIDE.md`
- Folder-specific instructions
- Existing repository conventions
- GitHub issue requirements

Do not independently resolve the conflict or modify repository conventions.

Instead:

1. Identify the conflicting instructions.
2. Explain the impact on the implementation.
3. Recommend a resolution.
4. Ask the task owner for approval before proceeding with the affected change.

Do not update shared documentation, coding standards, branch conventions, or PR templates as an incidental part of another issue. Propose a separate documentation task unless explicitly authorized.

---

## 10. Final Developer Handover

Once the PR is created, provide a concise handover.

**GitHub Issue:** `#<ISSUE>`
**Branch:** `feature/<ISSUE>`
**Pull Request:** PR URL

### Business Outcome
- What business problem was addressed?
- What functionality was delivered?

### Implementation
- What was implemented?
- Which Pervaxis capabilities were reused?
- Which architectural components were affected?

### Acceptance Criteria
- List each acceptance criterion and its implementation status.

### Verification
- Build results.
- Lint results.
- Unit and integration test results.
- Anything not verified.

### Risks and Follow-ups
- Known limitations.
- Outstanding concerns.
- New issues identified.

The task is complete from the developer's perspective only when the implementation is pushed, the PR is created, and verification results are documented.

With `AUTO_APPROVE=false`, PR approval and merging remain the responsibility of authorized reviewers. With
`AUTO_APPROVE=true`, the handover is the **Done** (or **Blocked**) status comment, posted after the merge.

---

## 11. Non-Negotiable Engineering Principles

Every developer and AI coding agent must follow these principles:

1. Understand the business requirement before writing code.
2. Understand the existing architecture before designing a solution.
3. Reuse existing Pervaxis capabilities wherever possible.
4. Never introduce functionality outside the approved issue scope.
5. Never compromise security, quality, or existing tests.
6. Ask before making changes that require owner approval.
7. Provide evidence for implementation and verification claims.
8. Maintain traceability from GitHub Issue to branch, commits, and PR.
9. Never make assumptions about unclear requirements.
10. Preserve the integrity and consistency of the existing Pervaxis architecture.

**Remember: The objective is not merely to complete a GitHub issue. It is to deliver the right business functionality while preserving the integrity, quality, security, and architectural consistency of Pervaxis Forge.**

---

## 12. Autonomous loop (`scripts/run-next-ticket.ps1`)

The owner moves issues to **Ready** and sets their Priority, then runs the script from the repository root:

```powershell
.\scripts\run-next-ticket.ps1 -Tool claude -DryRun          # show the queue, change nothing
.\scripts\run-next-ticket.ps1 -Tool claude -MaxTickets 5    # work through up to 5 Ready issues
.\scripts\run-next-ticket.ps1 -Tool copilot -DryRun         # -Tool is required: claude, copilot, codex or gemini
.\scripts\run-next-ticket.ps1 -Tool claude -Issue 308 -AutoApprove false   # one issue, interactive, you approve the gates
```

For each issue the script:

1. Stops if `.agent-loop/STOP` exists, the working tree is not clean, or the run limit is reached.
2. Updates `develop` from origin.
3. Picks the next **Ready**, open, unassigned issue of this repository, without a `blocked` or `needs-human` label,
   ordered by Priority (Urgent, High, Medium, Low, none) and then by age.
4. Claims it: assigns the current GitHub user and moves the card to **In progress**.
5. Starts a fresh headless session of the chosen AI tool with `AUTO_APPROVE=true` and a time limit.
6. Checks the card afterwards. If the agent ended without reaching **Done**, **In review** or **Blocked**, the script
   moves the card to **Blocked** and comments why.

Logs and a run summary are written to `.agent-loop/` (ignored by git). Create `.agent-loop/STOP` to end a run after the
current issue.
