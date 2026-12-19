# Benchmarking a PR (base vs head)

Goal: tell the reviewer whether the PR makes things faster, slower or allocate more, with numbers that were actually measured and whose raw output the reader can open. A number that was not produced by a command in this review never goes in `benchmarks`.

Stack-specific tools (BenchmarkDotNet, JMH, Lighthouse, runtime counters) are in `stacks/<stack>.md`. This file holds the rules that apply to every stack. `<tmp>` is the temporary folder defined in SKILL.md. Benchmarks build and run the PR's code: SKILL.md Step 3 says when that is allowed.

## 0. Rules for every level

- Same machine, same data, release/production build, one run at a time, nothing heavy running in parallel. Laptop on power.
- Base and head from separate worktrees outside the repo:
  `git worktree add "<tmp>/review-base" <base-sha>` and `git worktree add "<tmp>/review-head" <head-sha>`. Remove them when done (`git worktree remove`).
- Warm up before measuring; repeat; compare medians. Record the number of runs in `runs`.
- Noise: a difference inside the noise threshold is `same`. Defaults the tool applies: API, DB, web 10%; bundle 1%. Micro benchmarks have no default: set `noise_pct` from the tool's error margin (e.g. Error/Mean). The tool rejects a verdict that contradicts the threshold.
- A metric with no base value (code new in this PR) gets no verdict; compare it to a budget in `note` if the spec has one.
- Never run against production or a shared environment. Local or a disposable dev database only.
- Ask the user before reading `appsettings*`, `application*.yml`, `.env*` or connection strings, before installing a tool, and before starting the app. Never print secrets or tokens.
- Do not add benchmark projects, scripts or packages to the repository. Work in `<tmp>`.
- Save every raw output (exported JSON, CSV, plan text, summary) to `evidence/<sha7>/` next to the report and list the files in the benchmark's `evidence`. `measured: true` without evidence fails the check.
- Write `performance.environment` (machine, runtime version, DB version, data volume) and `performance.method_note` (what was run, in one or two sentences).

## 1. Which levels to run

| Level | When | Cost |
|---|---|---|
| Static (read the code) | Always (checklist kind `performance`) | none |
| `micro` | Changed CPU/allocation-heavy code that runs often: authorization handlers, middleware, mapping, rule evaluation, calculation loops, serialization, export builders, selectors/formatters on the frontend | 2-5 min |
| `db` | Changed queries, filters, joins, paging, or migration indexes | 1-3 min |
| `api` | High-risk PR on a hot request path (auth, middleware, common list endpoints), or `--bench api` | 5-10 min |
| `bundle` | Frontend PR that adds dependencies, changes imports or routes | 2-4 min |
| `web` | Frontend PR on a key page's loading path, or `--bench web` | 5-10 min |

Default: static always; micro, db and bundle when the risk is high and the change matches the row, or with `--bench`; api and web only with `--bench api` / `--bench web` or the user's yes. Anything not run goes to `performance.suggested` with the reason.

## 2. DB: query plans

1. Get the SQL of the changed query (see the stack file: EF `ToQueryString()`, Hibernate SQL log, or the repository code).
2. Use a local database with data close to production volume. Ask the user for the row counts that matter; seed with a script in `<tmp>`, never with real customer data.
3. Apply the base schema, run the query, then apply the head schema (including new migrations) and run again. Three runs each, median execution time:
   - PostgreSQL: `EXPLAIN (ANALYZE, BUFFERS) <query>;`
   - SQL Server: `SET STATISTICS IO, TIME ON;` + actual execution plan (`SET STATISTICS XML ON;`)
   - MySQL 8: `EXPLAIN ANALYZE <query>;`
4. Report: `Execution time`, main plan node (Index Seek/Scan vs Seq/Table Scan, Nested Loop vs Hash Join), `Rows`, logical reads / buffers. Save the plan text to evidence.

## 3. API on local under load

This is "running the app for real" on the reviewer's machine.

1. Tools (ask before installing): k6 (macOS `brew install k6`, Windows `winget install k6 --source winget`, Linux: the k6 package repository), plus the runtime-counter tool from the stack file.
2. Start the app from one worktree at a time, release build, against the local DB, on a fixed port (commands in the stack file).
3. Get a token for a local test user the way the user tells you (dev token endpoint, seeded test user). Never use a real person's account. Keep the token in an environment variable, never in the report or evidence.
4. Load with k6 (script in `<tmp>`):
   ```js
   import http from 'k6/http';
   export const options = { stages: [
     { duration: '15s', target: 50 },   // warm-up
     { duration: '60s', target: 50 },   // measured
   ], summaryTrendStats: ['p(50)', 'p(95)', 'p(99)'] };
   export default function () {
     http.get('http://localhost:5099/api/<endpoint>', { headers: { Authorization: `Bearer ${__ENV.TOKEN}` } });
   }
   ```
   `k6 run --summary-export "<evidence>/k6-<side>-<n>.json" load.js`, 3 runs per side.
5. During the measured minute, record runtime counters for the app process (stack file).
6. Stop the app, repeat for the other worktree.
7. Report: `p50`, `p95`, `p99`, `Throughput (req/s)`, `Errors (%)`, and the GC/runtime metrics from the stack file.

## 4. Writing the result

```json
{ "scenario": "GET /api/orders?page=1 (user Tenant A)", "level": "api", "tool": "k6 + dotnet-counters",
  "method": "50 VU × 60 s after 15 s warm-up", "runs": 3, "measured": true,
  "evidence": ["evidence/9f8e7d6/k6-base-1.json", "evidence/9f8e7d6/k6-head-1.json", "evidence/9f8e7d6/counters-head.csv"],
  "metrics": [
    { "name": "p95", "base": "41 ms", "head": "72 ms", "delta": "+76%", "verdict": "worse" },
    { "name": "% time in GC", "base": "2.1%", "head": "4.8%", "delta": "+2.7 pt", "verdict": "worse" } ],
  "note": "Seq Scan on Orders; see the DB row." }
```

- `verdict`: `better`, `same` (inside noise), `worse`; empty when there is no base.
- A worse p95/throughput beyond noise on a high-risk path is a `major` finding; a large regression on a hot path (e.g. p95 doubled) is a `blocker` unless the ticket accepts it.
- If a level could not run (no DB, no token, tool missing), say why in `notes` and move it to `suggested`.
