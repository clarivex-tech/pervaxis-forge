# GitHub Copilot instructions

The full rules for this repository are in `AGENTS.md` at the repository root, and the human guide is
`docs/DEVELOPER_GUIDE.md`. Read them before suggesting or making changes. The most important points:

- Work from the GitHub issue you were given and the spec it links to. Plan first, then implement in small steps.
- Follow `docs/DEVELOPER_PROTOCOL.md` step by step. Branches are `feature/<issue#>` from `develop`; pull requests go into
  `develop` titled `#<issue#> - Short description`. Never push to `develop` or `main`.
- Every change needs tests. Never delete, skip or weaken a test. Keep changes small and limited to the issue.
- C# files and Angular `.ts` files start with the license header. Pin NuGet versions (never `*`). Angular uses Signals
  and Angular Material only. Match the surrounding style (tabs, single quotes); never reformat whole files.
- The repository is public: never write secrets, tokens, keys, personal emails or AWS account IDs anywhere.
- Ask the human before touching AWS, authentication, secrets, database migrations, workflows or dependencies. With
  `AUTO_APPROVE=true`, move the issue to Blocked instead (protocol section 0.1).
- Merging to `develop` deploys to AWS. The owner merges, except that with `AUTO_APPROVE=true` you merge your own PR into
  `develop` once every check passes (protocol section 0). Never merge into `main`.
