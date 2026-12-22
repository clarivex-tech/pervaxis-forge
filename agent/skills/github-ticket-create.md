# Skill: create a GitHub ticket
How to ask: `Create a GitHub ticket for this requirement: <requirement>.`
Example: `Create a GitHub ticket for this requirement: the wizard should remember the last vertical I picked.`

The fields come from the issue forms in `.github/ISSUE_TEMPLATE/`. Do not add, drop or rename fields here; if a form
changes, follow the form.

## 1. Understand first
- Read the requirement, `docs/BACKLOG.md` and the specs in `docs/` it touches. Search open issues for a duplicate:
  `gh issue list --repo clarivex-tech/pervaxis-forge --state open --search "<keywords>"`. If one exists, stop and link it.
- Ask the owner when the outcome, the scope or "done" is unclear. Do not guess.
- One ticket is one outcome that fits one PR. If it needs several PRs, propose a parent feature plus stories.

## 2. Pick the form
- Something works wrongly: **Bug** (`bug.yml`, title `Bug: <what is wrong>`, label `bug`).
- Anything else: **Story** (`story.yml`, title `<Short outcome>`).

## 3. Fill every required field
**Story**
- **Why:** the problem or goal and who it is for, in plain words.
- **What to do:** a short list of changes. Name the projects, folders or files when known.
- **Done when:** observable, checkable results, one per line, including the tests that prove them.
- **Links and dependencies:** specs in `docs/`, related issues, `Depends on #N`.
- **Needs the owner's attention?:** every item from `AGENTS.md` "Stop and ask" it touches (AWS, auth, migration,
  workflows, dependencies), or "None of these".

**Bug**
- **What should happen**, **What happens instead** (exact error), **Steps to reproduce**, **Where**, **Notes** (run links).

## 4. Check before creating
- No secrets, tokens, account IDs, personal emails or customer data (the repository is public).
- Each "Done when" line can be checked by someone else. No "works well" or "is fast".
- Scope is one PR and does not repeat another ticket.

## 5. Create and place it
1. Show the owner the title and body and wait for OK.
2. Create it with a body file (PowerShell breaks long inline bodies):
   `gh issue create --repo clarivex-tech/pervaxis-forge --title "<title>" --body-file <file>` (add `--label bug` for bugs).
3. Add it to the board: `.\scripts\agent-board.ps1 -Issue <N> -Status Backlog` (the owner moves it to Ready).
4. Report the issue number and link.
