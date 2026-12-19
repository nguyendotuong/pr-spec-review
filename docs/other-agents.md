# Using pr-spec-review with other agents

[Tiếng Việt](other-agents.vi.md)

`pr-spec-review` follows the open [Agent Skills](https://agentskills.io/specification) format: a folder with `SKILL.md`, `references/` and `scripts/`. Any agent that supports Agent Skills and can run shell commands on your machine can use it. This guide covers installing and calling it outside Claude Code, and what works differently.

Paths and commands below were checked against each vendor's documentation on 2026-12-19 (section 8). They change between versions; if the skill does not show up, check the vendor's page.

## 1. Which agents work

The skill runs `git`, `gh` or `az`, and `dotnet` on your machine, and for benchmarks a local database, k6 or browser tools. An agent that cannot run commands locally cannot use it.

| Agent | Works? | Notes |
|---|---|---|
| Claude Code | Yes | Runs only when called by name (`disable-model-invocation`) |
| GitHub Copilot: CLI, agent mode in VS Code | Yes | VS Code also honours `disable-model-invocation` |
| OpenAI Codex: CLI, IDE extension | Yes | Sandbox: see section 6 |
| Antigravity CLI and app | Yes | Gemini CLI was replaced by Antigravity CLI on 2026-06-18 for unpaid and Google One users; Gemini CLI reads the same `~/.agents/skills` |
| Copilot cloud agent and code review on GitHub.com | Partly, not tested | Runs on GitHub's machines: no benchmarks against your local database, and the report is not written on your machine |
| Cursor | Not verified | Its skills page redirected to another site when this guide was written |
| Chat-only assistants (web or mobile chat) | No | Cannot run commands on your machine or read your repository |

## 2. Requirements

The same as with Claude Code, whatever the reviewed PR's stack:

- .NET SDK 10 or later (`dotnet --version`) for the report tool.
- `git`, and to read the PR: a GitHub or Azure DevOps MCP server, or `gh` (`gh auth login`) or `az` with the `azure-devops` extension (`az login`). Without any of them the agent asks you to paste the PR.
- Optional: a Jira or Azure DevOps MCP server for tickets; k6, dotnet-counters, JMH or Lighthouse for benchmarks (`references/stacks/<stack>.md`).

## 3. Install

The folder name must be `pr-spec-review`, the same as `name` in `SKILL.md`.

### One copy for every agent

GitHub Copilot, OpenAI Codex and Antigravity all read `~/.agents/skills`. Clone there once:

```bash
git clone https://github.com/nguyendotuong/pr-spec-review.git ~/.agents/skills/pr-spec-review
```

Claude Code reads `~/.claude/skills`, so link the same folder there.

macOS or Linux:

```bash
mkdir -p ~/.claude/skills
ln -s ~/.agents/skills/pr-spec-review ~/.claude/skills/pr-spec-review
```

Windows (PowerShell; a junction needs no administrator rights):

```powershell
New-Item -ItemType Directory -Force "$env:USERPROFILE\.claude\skills" | Out-Null
New-Item -ItemType Junction -Path "$env:USERPROFILE\.claude\skills\pr-spec-review" -Target "$env:USERPROFILE\.agents\skills\pr-spec-review"
```

Update: `git -C ~/.agents/skills/pr-spec-review pull`.

### Paths per agent

| Agent | Personal (every repository) | Per repository (committed with the code) |
|---|---|---|
| Claude Code | `~/.claude/skills/` | `.claude/skills/` |
| GitHub Copilot | `~/.copilot/skills/`, `~/.agents/skills/` | `.github/skills/`, `.claude/skills/`, `.agents/skills/` |
| OpenAI Codex | `~/.agents/skills/` | `.agents/skills/` in the working folder or any parent up to the repository root |
| Antigravity | `~/.agents/skills/`, `~/.gemini/config/skills/` (takes precedence) | `.agents/skills/` |
| Gemini CLI | `~/.gemini/skills/` or `~/.agents/skills/` | `.gemini/skills/` or `.agents/skills/` |

**For a whole team:** put the skill in `.agents/skills/pr-spec-review/` of the repository; Copilot, Codex, Antigravity and Gemini CLI read it there. For Claude Code users add `.claude/skills/pr-spec-review` as a link to it (Copilot reads `.claude/skills/` too). Changes under `.agents/` and `.claude/` should go through a reviewed pull request like any other agent configuration.

## 4. Call the skill

| Agent | How |
|---|---|
| Claude Code | `/pr-spec-review <PR URL> --lang both` |
| GitHub Copilot | `/pr-spec-review <PR URL> --lang both` |
| OpenAI Codex (CLI, IDE) | `$pr-spec-review <PR URL> --lang both`, or pick it from `/skills` |
| Codex in the ChatGPT app | type `@` and choose `pr-spec-review` |
| Antigravity | `/pr-spec-review <PR URL> --lang both` |
| Gemini CLI | name the skill in your request and accept the activation prompt |

A request that works in any agent:

```text
Use the pr-spec-review skill to review https://github.com/<org>/<repo>/pull/123 --lang both.
Do not run API benchmarks.
```

The options (`--lang`, `--bench`, `--bench api`, `--bench web`, `--analogy on|off`, `--code-review`) are plain text in the request; every agent reads them the same way.

## 5. What works differently

| Topic | Claude Code | Other agents |
|---|---|---|
| Runs only when called by name | Yes (`disable-model-invocation: true`); VS Code Copilot honours it too | Copilot CLI, Codex, Antigravity and Gemini CLI may pick a skill on their own when a request matches it. The skill's description tells the agent to run only when named, so name it to be sure. Gemini CLI asks before it activates a skill. Codex can turn off automatic use per skill in its own configuration (see its skills page) |
| `--code-review` | Runs Claude Code's `code-review` skill | Runs the agent's own code-review skill or command if it has one; otherwise the agent says so and the hidden-bug checklist (`references/checklists.md`) still runs |
| Tickets | Jira or Azure DevOps MCP server, `az boards`, a local file, or pasted | The same, with the agent's own MCP servers |
| Report | `dotnet run --project scripts/PrReport ...` | The same command |

## 6. Notes per agent

- **Sandboxed agents (for example Codex):** reports are written to `~/pr-reviews/`, outside the reviewed repository, and `gh`, `az` and the Mermaid CDN need the network. If the sandbox blocks either, allow it when asked; the skill never writes the report inside the reviewed repository instead.
- **Agents that ask before each shell command:** allow the read-only ones (`gh pr view`, `gh pr diff`, `git show`, `git diff`, `dotnet run --project <skill>/scripts/PrReport`) to review faster.
- **Every agent:** mutation checks and benchmarks build and run the PR's code, and reading connection strings, installing tools or starting the app needs your yes (`SKILL.md` Step 3, `references/benchmarking.md`). Do not switch on approve-everything modes when reviewing someone else's PR.

## 7. Check the install

1. The agent lists the skill:
   - Copilot CLI: `/skills list`, or `copilot skill list` in a terminal.
   - Codex: `/skills`.
   - Antigravity: `/skills reload` prints the skills it loaded; in the IDE, the **Customizations** menu.
   - Gemini CLI: `/skills list`, or `gemini skills list --all`.
   - Claude Code: type `/pr-spec-review`.
2. Run it on a merged PR with `--lang vi` and no benchmarks.
3. Open the HTML in `~/pr-reviews/<repo>/PR-<n>/`. If diagrams are blank on a machine without internet, render again with `--mermaid shared:<path to mermaid.min.js>`.

Common problems:

| Symptom | Fix |
|---|---|
| The agent does not see the skill | Wrong folder, or a folder name other than `pr-spec-review`; restart the agent |
| `gh: authentication required` | `gh auth login`; in a sandbox, check that the network is allowed |
| `dotnet: command not found` or SDK too old | Install the .NET SDK 10 or later |
| Verdict "Blocked" although the PR has a ticket | The agent could not read the ticket: connect a Jira or Azure DevOps MCP server, put the ticket in `.claude/tickets/<KEY>.md` (or the profile's `ticket.file`), or paste it |
| The skill started on a normal review request | Your agent picked it automatically; name the skill you want, or turn off automatic use in that agent's settings |

## 8. Sources (checked 2026-12-19)

- Agent Skills specification: https://agentskills.io/specification
- GitHub Copilot: https://docs.github.com/en/copilot/concepts/agents/about-agent-skills and https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/add-skills
- VS Code: https://code.visualstudio.com/docs/agents/reference/agent-skills-reference
- OpenAI Codex: https://learn.chatgpt.com/docs/build-skills
- Gemini CLI: https://geminicli.com/docs/cli/skills/
- Antigravity: https://antigravity.google/docs/skills
