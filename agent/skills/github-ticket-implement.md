# Skill: implement a GitHub ticket
How to ask: `Implement ticket #<number>.` Add `AUTO_APPROVE=true` to let the agent run it end to end.
Example: `Implement ticket #421.`

This skill is an entry point. The mandatory process is `docs/DEVELOPER_PROTOCOL.md`; read it fully and follow it.
If it and this skill ever differ, the protocol wins.

Treat the short prompt as the protocol's starter prompt (protocol "How to start") with `AUTO_APPROVE=false` unless
the prompt says `AUTO_APPROVE=true`.

Checklist (each step is a protocol section):
1. Read the issue and its comments, the linked specs and the project notes for the folders you will change (section 2).
2. Post the plan: files, tests, risks, and how each "Done when" line will be verified. Wait for approval (section 3).
3. Update `develop` from origin, then create `feature/<number>`. Preserve local work (section 4).
4. Small commits, `type(scope): summary`, tests with every change (section 5).
5. Run the `AGENTS.md` commands for every project you touched and report the real results (section 6).
6. PR into `develop`, titled `#<number> - Short description`, with `Closes #<number>` (section 7).
7. Stop for the owner on any section 8 checkpoint (AWS, auth, secrets, migrations, workflows, dependencies, deletes).
8. Status comments and board updates with `scripts/agent-board.ps1` (section 0.2 and 0.3); handover (section 10).
