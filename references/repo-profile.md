# Repository profile: `.claude/pr-review.json`

Optional file in the reviewed repository. It tells the skill what it would otherwise detect or ask: stack, git host, Sonar project, how to build and run one test, where tickets and rules are, and which areas are high risk. Without it the skill detects what it can (SKILL.md Step 0) and says once in chat which defaults it used. Suggest creating the file when a default had to be guessed; never create it in the repository without the user's yes.

The skill reads it at the PR's base SHA, never from the PR's head: its commands run on the reviewer's machine, so a PR must not be able to change them. A PR that changes this file is reviewed like any other change.

```json
{
  "stack": ["dotnet"],
  "host": "github",
  "repo_url": "https://github.com/org/sample-app",
  "ticket": {
    "key_pattern": "PROJ-\\d+",
    "file": ".claude/tickets/{key}.md",
    "fetch_hint": "Export the ticket to .claude/tickets/{key}.md"
  },
  "docs_root": "docs",
  "rules": ["AGENTS.md", "docs/rule/*.md", "CLAUDE.md"],
  "sonar": { "url": "https://sonarcloud.io", "project_key": "org_sample-app" },
  "commands": {
    "build": "dotnet build -c Release",
    "test_one": "dotnet test tests/SampleApp.UnitTests -c Release --no-build --filter \"FullyQualifiedName~{test}\"",
    "unit_test_projects": ["tests/SampleApp.UnitTests"]
  },
  "db": { "engine": "postgresql", "migrations": "liquibase", "changelog": "db/changelog" },
  "high_risk_areas": [
    "inventory balances and transactions",
    "order and shipment state transitions",
    "payments",
    "tenant filtering"
  ],
  "extra_checks": [
    "Tenant scope comes from the principal's tenant_id claims (all of them), never from the query string",
    "Inventory balance and inventory transaction are written in the same transaction",
    "Contended entities use a concurrency token and retry on DbUpdateConcurrencyException"
  ]
}
```

| Field | Meaning | Default when absent |
|---|---|---|
| `stack` | One or more of `dotnet`, `java`, `react`; loads `stacks/<name>.md` | Detected from project files |
| `host` | `github` or `azure-devops` | From `git remote get-url origin` |
| `repo_url` | Web URL of the repository, for file and commit links | From the PR URL |
| `ticket.key_pattern` | Regex of ticket keys in PR titles/bodies | `[A-Z][A-Z0-9]+-\d+` |
| `ticket.file` | Local ticket file; `{key}` is replaced. Used when no Jira MCP server or Azure DevOps work item gives the ticket (SKILL.md Step 4) | `.claude/tickets/{key}.md` |
| `ticket.fetch_hint` | What to tell the user when the ticket file is missing | Ask the user to paste the ticket |
| `docs_root` | Folder of docs pages referenced by `Docs:` | `docs` |
| `rules` | Rule files to read (globs) | `AGENTS.md`, `CLAUDE.md`, `docs/rule/*.md` |
| `sonar.url`, `sonar.project_key` | Sonar server and project, for the Web API when the PR shows only the gate (`git-hosts.md`) | Read the gate from the PR only |
| `commands.build`, `commands.test_one` | Build and run a single test in the review worktree, for the mutation check and benchmarks; `{test}` is the test name. The full suite is never run: CI does that | The stack file's defaults |
| `commands.unit_test_projects` | Test projects that run without external services; a mutation check on a test elsewhere is `not_run` | All test projects |
| `db` | Engine and migration tool, for plans and breaking-change checks | Detected from the diff |
| `high_risk_areas` | Added to the generic high-risk list in Step 11 | none |
| `extra_checks` | Added as rows to the `hidden_bugs` checklist when the diff touches the area | none |

Monorepo with several stacks (e.g. `api/` in .NET and `web/` in React): give `stack` both values and put per-folder commands under `commands` with a prefix, e.g. `"api.test_one"`, `"web.test_one"`; the skill runs the ones whose folder the PR touches.
