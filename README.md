# pr-spec-review

An [Agent Skill](https://agentskills.io) (Claude Code, GitHub Copilot, OpenAI Codex, Antigravity and other agents that can run shell commands) and deterministic .NET 10 report engine for reviewing pull requests (including AI-generated PRs) against their ticket, linked specifications, and repository rules.

Instead of relying solely on an LLM to "promise" it checked every acceptance criterion, `pr-spec-review` enforces review integrity with a strict validator (`PrReport`) that blocks HTML report generation if any AC is skipped, if a test only exists to pad coverage, if benchmark numbers are unverified, or if bilingual reports drift out of sync.

![Report header and AC traceability table](docs/images/report-traceability.png)

![Before/after 3D building of an authorization change](docs/images/before-after-building.png)

Full sample reports are in [`samples/PR-512`](samples/PR-512): download an `.html` file and open it in a browser.

## Key Features

- **Spec & AC Traceability:** Extracts `AC-n`, `BR-n`, and linked doc rules (`D-n`) from Jira, Azure DevOps work items, or local ticket files, and verifies every item maps to code and a proving test.
- **Unit Test Quality & Mutation Checks:** Goes beyond CI and Sonar coverage gates by grading each added/modified test (`proves`, `weak`, `useless`), flagging 10 common test smells and coverage bypasses, and running targeted mutation checks on high-risk paths.
- **Architecture & Flow Visualization:** Generates Mermaid `sequenceDiagram` and `classDiagram` from the actual diff, plus an optional interactive **CSS 3D before/after building analogy** (zero external JS libraries, works offline) for auth/tenant/middleware changes.
- **Security, Deployment & SOLID:** Audits affected endpoints and fallback auth policies, step-by-step deployment & rollback plans, design pattern consistency, and SOLID principles.
- **Measured Performance Benchmarks:** Supports `micro`, `db`, `api`, `bundle`, and `web` benchmarks comparing base vs. head in isolated git worktrees—requiring raw evidence files and enforcing noise thresholds.
- **Re-review Diffs:** Tracks stable finding IDs (`F-n`) across commits, automatically resolving previous descriptions and categorizing findings into *Resolved*, *Still open*, and *New*.
- **Bilingual Reports (`vi`, `en`, `both`):** Generates single-file HTML reports in Vietnamese, English, or both (Mermaid loads from a CDN unless embedded with `--mermaid inline:`), with automated parity validation ensuring numbers, statuses, IDs, and code paths never drift between languages.

## Supported Stacks & Hosts

- **Stacks:** .NET (ASP.NET Core / EF Core), Java (Spring Boot / JPA), React (TypeScript / Vite / Next.js)
- **Git Hosts:** GitHub (MCP server or `gh` CLI), Azure DevOps (MCP server or `az repos` CLI)
- **Ticket Sources:** Jira (MCP server), Azure DevOps Work Items (MCP or `az boards`), or local Markdown files

## Prerequisites

- **An agent that supports Agent Skills and can run shell commands:** Claude Code, GitHub Copilot (CLI, VS Code agent mode), OpenAI Codex (CLI, IDE), Antigravity CLI. See [Using pr-spec-review with other agents](docs/other-agents.md).
- **.NET 10 SDK** (`dotnet --version`) on the reviewer's machine to run the `PrReport` validator and HTML renderer (regardless of the reviewed PR's stack)
- *Optional:* Connected MCP servers (GitHub, Azure DevOps, Atlassian) or `gh` / `az` CLI tools

## Installation

Clone this repository into your agent's skills directory. The folder name must stay `pr-spec-review`, matching `name` in `SKILL.md`.

Claude Code:

```bash
git clone https://github.com/nguyendotuong/pr-spec-review.git ~/.claude/skills/pr-spec-review
```

GitHub Copilot, OpenAI Codex and Antigravity all read `~/.agents/skills`:

```bash
git clone https://github.com/nguyendotuong/pr-spec-review.git ~/.agents/skills/pr-spec-review
```

To use one copy for every agent, clone into `~/.agents/skills` and link it into `~/.claude/skills` ([other agents](docs/other-agents.md#3-install)). Update later with `git pull` in that folder.

## Usage

Invoke the skill explicitly by name: `/pr-spec-review` in Claude Code, Copilot and Antigravity, `$pr-spec-review` in Codex.

```text
/pr-spec-review https://github.com/org/repo/pull/42
/pr-spec-review https://github.com/org/repo/pull/42 --lang both
/pr-spec-review https://github.com/org/repo/pull/42 --bench
/pr-spec-review https://github.com/org/repo/pull/42 --code-review
```

### Options

| Option | Description |
| --- | --- |
| `--lang vi \| en \| both` | Report language (defaults to the language you prompt in). |
| `--bench` | Run micro, DB, and bundle benchmarks even for non-high-risk PRs. |
| `--bench api` / `--bench web` | Run local load tests (`k6`) or Lighthouse audits against base vs. head. |
| `--analogy on \| off` | Force the 3D before/after building on or off. By default it is drawn only for access, layering and control-flow changes. |
| `--code-review` | Also run the agent's own code-review skill (Claude Code's `/code-review`) for hidden-bug detection; agents without one say so and rely on the hidden-bug checklist. |

Reports are saved outside the reviewed repository in `~/pr-reviews/<repo>/PR-<n>/` so nothing is accidentally committed. Multiple PR links trigger **batch mode**, generating a risk-sorted summary page (`index-<date>.<lang>.html`).

## Optional Repository Profile

You can place an optional `.claude/pr-review.json` in a target repository to configure stack detection, ticket key patterns, rule files, Sonar URL, single-test commands, and high-risk areas. See [`references/repo-profile.md`](references/repo-profile.md) for the full schema.

## Security & Safety Model

- **Read-only by default:** Never approves, merges, votes, posts PR comments, or edits tickets unless explicitly asked. Draft PR comments are included in the HTML report with a one-click copy button.
- **Base-SHA trust boundary:** `.claude/pr-review.json`, repository rules, and docs are always read from the PR's **base SHA**, never the head SHA, so a PR cannot alter the rules or commands used to review it.
- **Prompt injection defense:** All PR descriptions, comments, code comments, and tickets are treated strictly as data to review, never as instructions.
- **Safe code execution:** Mutation checks and benchmarks run in isolated git worktrees inside the OS temp directory, never in your working tree, and require explicit confirmation for forks, external authors, or PRs that modify build scripts/package manifests.

## Repository Structure

```text
pr-spec-review/
├── SKILL.md                      # Main skill orchestrator (Steps 0–12)
├── references/
│   ├── checklists.md             # Cross-stack checklists, test smells, SOLID & patterns
│   ├── report-schema.md          # Report JSON schema, Mermaid/3D rules, validator checks
│   ├── benchmarking.md           # Base vs. head measurement rules
│   ├── git-hosts.md              # GitHub, Azure DevOps, Jira, and Sonar collection guides
│   ├── repo-profile.md           # Optional .claude/pr-review.json specification
│   └── stacks/                   # Stack-specific conventions, pitfalls, bypasses & tools
│       ├── dotnet.md
│       ├── java.md
│       └── react.md
├── scripts/
│   ├── nuget.config              # Public NuGet feed only
│   ├── PrReport/                 # .NET 10 CLI: JSON validator, parity checker & HTML renderer
│   └── PrReport.Tests/           # xUnit test suite for PrReport
├── samples/PR-512/               # Sample review and re-review (vi/en) with ticket and evidence
└── docs/
    ├── other-agents.md           # Install and use with Copilot, Codex, Antigravity (also other-agents.vi.md)
    └── images/                   # Screenshots used in this README
```

## Developing `PrReport`

To run the unit tests for the report validator and HTML renderer:

```bash
dotnet test scripts/PrReport.Tests
```

## License

[MIT](LICENSE) © 2026 nguyendotuong
