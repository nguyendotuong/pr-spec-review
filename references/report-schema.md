# Report JSON schema and checks

`scripts/PrReport` reads this JSON, checks it, and writes the HTML. Field names are snake_case. A misspelt or unknown field is an error (so a typo cannot silently drop a section); an explicit `null` for a list is an error (omit the field instead). Text fields accept `backticks` for code; a backticked repo path such as `` `src/Api/Auth/PermissionCache.cs:22` `` (or `:22-30`) becomes a link to that file at the PR's head commit. Write paths repo-relative.

```json
{
  "lang": "vi",
  "generated_at": "2026-12-19 09:30",
  "stack": ["dotnet"],
  "pr": {
    "number": 456, "title": "feat(orders): validate order quantity",
    "url": "https://github.com/org/repo/pull/456", "author": "dev-name",
    "base": "dev", "head": "feat/PROJ-123-order-quantity", "head_sha": "a1b2c3d4e5f6",
    "host": "github | azure-devops", "repo_url": "https://github.com/org/repo",
    "files": 9, "additions": 240, "deletions": 31
  },
  "ticket": { "key": "PROJ-123", "url": "https://<site>.atlassian.net/browse/PROJ-123" },
  "docs": ["SPEC-01 §3"],

  "verdict": "ready | changes | blocked",
  "verdict_reason": "One or two sentences.",
  "risk": "high | medium | low",

  "re_review": {
    "previous_sha": "4c3b2a1d0e", "previous_report": "4c3b2a1.vi.html",
    "resolved": ["F-4"], "still_open": ["F-1"], "new": ["F-5"],
    "note": "What changed since the previous review, in one or two sentences."
  },

  "spec_items": ["AC-1", "AC-2", "AC-3", "BR-1", "D-1"],
  "spec_summary": {
    "goal": "2-4 sentences: what the PR must achieve, in the reviewer's words.",
    "scope": ["..."],
    "out_of_scope": ["..."]
  },
  "spec_gaps": ["Ambiguous, contradictory or TBD items in the ticket/docs"],

  "traceability": [
    { "id": "AC-1", "requirement": "short", "code": "`src/Application/Orders/CreateOrderHandler.cs:42`",
      "test": "`CreateOrderTests.Rejects_zero_quantity`",
      "status": "done | partial | missing | contradicts | later", "note": "" }
  ],
  "out_of_scope_changes": ["Renamed `X` to `Y` in 4 files"],

  "test_quality": {
    "ci": { "status": "passed | failed | pending | none", "url": "https://...", "summary": "2 checks passed" },
    "sonar": { "gate": "passed | failed | none", "new_coverage": "84.2%", "url": "https://...", "summary": "0 new bugs, 1 new code smell" },
    "diff": { "added": 9, "modified": 2, "deleted": 0, "skipped": 1 },
    "tests": [
      { "name": "`CreateOrderTests.Rejects_zero_quantity`", "items": ["AC-1"],
        "verdict": "proves | weak | useless",
        "smells": ["no_assert | weak_assert | mirrors_impl | mock_only | wrong_target | happy_path_only | expected_not_from_spec | trivial | flaky | swallowed"],
        "evidence": "`tests/UnitTests/CreateOrderTests.cs:31`", "finding": "F-3", "note": "" }
    ],
    "bypasses": [
      { "kind": "exclusion | suppression | skipped_test | deleted_test | bent_expected | threshold_lowered",
        "location": "`sonar-project.properties:12`", "change": "Adds `src/Application/Auth/**` to `sonar.coverage.exclusions`",
        "justified": false, "finding": "F-4", "note": "Reason, required when justified" }
    ],
    "mutation_checks": [
      { "item": "AC-1", "change": "Removed the `Quantity > 0` rule in `CreateOrderValidator.cs:18`",
        "test": "`CreateOrderTests.Rejects_zero_quantity`", "result": "killed | survived | not_run",
        "evidence": "evidence/a1b2c3d/mutation-AC-1.log", "note": "Why it was not run, if not_run" }
    ],
    "note": "Optional summary of the test review"
  },

  "flow": {
    "description": "2-3 sentences on how the request travels through the layers.",
    "analogy": {
      "title": "Bảo vệ toà nhà", "summary": "1-2 sentences: before vs after in everyday words.",
      "before": { "caption": "...", "end_text": "What happens to the actor before the PR",
        "floors": [ { "label": "Cổng chính",
                      "gates": [ { "label": "Kiểm tra thẻ ID", "state": "existing", "result": "có thẻ → qua" } ] },
                    { "label": "Tầng 3 · Kế toán", "rooms": ["Thanh toán"] } ] },
      "after": { "caption": "...", "end_text": "...",
        "floors": [ { "label": "Tầng 3 · Kế toán",
                      "gates": [ { "label": "Giấy phép Kế toán", "state": "new",
                                   "result": "không có → chặn", "blocked": true } ] } ] },
      "mapping": [ { "real": "Giấy phép theo tầng", "code": "`[Authorize(Policy = ...)]`", "state": "new" } ]
    },
    "components": [
      { "name": "`CreateOrderCommand`", "layer": "Application",
        "role": "Command (MediatR request)", "change": "new | modified | removed" }
    ],
    "sequence": "sequenceDiagram\n  participant API as OrderController\n  ...",
    "class_diagram": "classDiagram\n  class IOrderRepository{<<interface>>}\n  ..."
  },

  "patterns": [
    { "name": "CQRS + MediatR", "where": "`CreateOrderHandler`",
      "assessment": "ok | warn | bad", "note": "Consistent with existing handlers." }
  ],
  "pattern_suggestions": [
    { "where": "`src/Application/Orders/DiscountCalculator.cs:31`", "problem": "`switch` on discount type grows with every ticket (OCP)",
      "pattern": "Strategy", "why": "New type = new class; costs one interface and DI registration",
      "timing": "now | later" }
  ],

  "security": {
    "note": "Optional one-line summary.",
    "endpoints": [
      { "endpoint": "POST /api/orders", "protection": "`[Authorize(Policy = \"Orders.Create\")]`",
        "scope": "Tenant from the principal", "status": "pass | warn | fail | na",
        "evidence": "`src/Api/Controllers/OrdersController.cs:31`" }
    ]
  },

  "deploy": {
    "note": "Optional one-line summary.",
    "steps": ["Run migration `ord-004` before the API", "Set `Order:MaxQuantity` in every environment"],
    "rollback": "How to undo, and what cannot be undone."
  },

  "performance": {
    "method_note": "What was run, in one or two sentences.",
    "environment": "Machine, runtime version, DB version, data volume",
    "benchmarks": [
      { "scenario": "GET /api/orders?page=1", "level": "micro | db | api | bundle | web",
        "tool": "k6 + dotnet-counters", "method": "50 VU × 60 s", "runs": 3, "noise_pct": 10,
        "measured": true, "evidence": ["evidence/a1b2c3d/k6-head-1.json"],
        "metrics": [ { "name": "p95", "base": "41 ms", "head": "72 ms", "delta": "+76%",
                       "verdict": "better | same | worse", "noise_pct": 10 } ],
        "note": "" }
    ],
    "notes": ["Observations and reasons a level was not run."],
    "suggested": ["Benchmarks worth running that were not run"]
  },

  "checklists": [
    { "kind": "convention | breaking | hidden_bugs | security | deploy | tests | solid | performance | other",
      "title": "Optional; defaults to the kind's label",
      "items": [ { "check": "Handlers return `Result<T>`", "status": "pass | warn | fail | na",
                   "evidence": "`src/Application/X/Handler.cs:42`" } ] }
  ],

  "findings": [
    { "id": "F-1", "severity": "blocker | major | minor", "category": "Bug | Breaking | Security | Deploy | Performance | Convention | Spec | Test",
      "location": "`src/Application/X/Handler.cs:57`", "issue": "...", "fix": "...",
      "confidence": 90, "source": "pr-spec-review | code-review",
      "comment": "Ready-to-paste PR comment in the report language." }
  ],

  "human_must_check": ["`src/Infrastructure/Orders/OrderRepository.cs:88`: concurrency retry loop"],
  "approval_note": "Plain text, 3-5 lines. Only when verdict is ready."
}
```

## Diagrams

Mermaid (`flow.sequence`, `flow.class_diagram`) fails silently in the browser, so write it plainly:
- The first line is `sequenceDiagram` or `classDiagram`.
- Sequence participants: a short ASCII id, the class name after `as`: `participant AuthZ as PermissionAuthorizationHandler`. Vietnamese or other non-ASCII names go only after `as`.
- Generics: `Result~T~` in class diagrams, `Result of T` in sequence messages; never `<` or `>` in names.
- No `;`, `#` or unescaped quotes inside message text; keep messages short (method name and the key argument).

Before/after building (`flow.analogy`): floors are the layers or steps a request passes through, gates are checks or processing steps on a floor, rooms are data partitions (tenant, branch, department).
- `before` from the base code, `after` from the head code; each gate's `state` (`existing | new | changed | removed`) matches the diff. Never draw a check the code does not have.
- One concrete actor (for example "nhân viên chi nhánh A") and what they try to reach; each gate has a short `result` for that actor and `blocked: true` on the gate that stops them; `end_text` says what happens before and after.
- `mapping`: one row per real-world element to its code element, covering every new, changed or removed gate.
- At most 5 floors, 3 gates and 4 rooms per floor (larger does not fit the drawing); labels up to 22 characters.
- Other changes in the same model: caching = a storeroom on a floor, outbox = a mailroom that sends letters after the door closes, rate limiting = a turnstile, a frontend route guard = a receptionist who only points the way (the guard behind the door is the backend).

Where each part appears in the HTML: checklists of kind `solid` under design patterns, `security` under Security, `deploy` under Deployment, `performance` under Performance; every other kind under Checklist.

## What `check` enforces (and `render` refuses to write HTML until fixed)

Spec coverage
- `spec_items` is required unless the verdict is `blocked`; every id in it has a traceability row.
- With `--ticket <file>`: every `AC-n`/`BR-n` in the ticket file has a traceability row.
- With `--ticket`, ids are read only under headings that name acceptance criteria or business rules (`git-hosts.md`, "Tickets"); a ticket without such headings is scanned whole.
- Ids are unique; `done` needs `code`, and outside low risk also `test` and at least one entry in `test_quality.tests` with verdict `proves` listing the item; a `done` item whose mutation check `survived` is an error.
- Low risk: a `done` item with neither `test` nor `note` is a warning (say how it was verified).

Test quality
- `proves` cannot carry `no_assert`, `mirrors_impl`, `mock_only`, `wrong_target`, `trivial` or `swallowed`.
- `weak` and `useless` must list their smells.
- A `useless` test that lists spec items needs a `finding` whose severity is `blocker` or `major`; a `useless` test without items and without a finding is a warning.
- An unjustified bypass needs a `blocker` or `major` finding; a justified one needs `note`.
- Risk high with at least one `done` item: at least one mutation check. `not_run` without `note` is a warning.
- Fewer reviewed tests (`tests` plus `skipped_test` bypasses) than `diff.added + diff.modified` is a warning. The diff counts test methods; a parameterized test is one, whatever its data rows.

Required sections
- Risk high: non-empty checklists `breaking`, `hidden_bugs`, `security`, `tests`; `test_quality` with `ci` and `sonar`; `deploy.rollback`; 2-4 `human_must_check` items.
- Risk medium: `hidden_bugs`, `tests`, `test_quality` with `ci` and `sonar`.

Verdict
- No ticket key → `blocked`.
- `ready` is impossible with a blocker/major finding, a `missing`/`contradicts` item, failed CI or a failed Sonar gate.
- `approval_note` only, and always, when `ready`.

Findings
- Every finding has a unique `id` (`F-n`, stable across re-reviews).
- `source` is empty, `pr-spec-review` or `code-review`.
- Own findings (`source` empty or `pr-spec-review`) need confidence ≥ 80; lower goes to `human_must_check`.
- Blocker/major without `comment` is a warning.

Benchmarks
- `measured: true` needs `evidence`; missing `runs` is a warning.
- A metric with no base has no verdict.
- Percent deltas: beyond the noise threshold cannot be `same`; inside it must be `same`.

Re-review
- `previous_sha` required; `resolved` ids are not in `findings`; every finding is in `still_open` or `new`.
- The previous report `<previous_sha7>.<lang>.json` is loaded from the same folder (missing: a warning, and resolved findings show without their description). Against it: the head SHAs match; every id in `resolved` or `still_open` was a previous finding; no id in `new` was used before; every previous finding is in `resolved` or `still_open`.

Diagrams
- `flow.sequence` starts with `sequenceDiagram` and its participant ids are ASCII identifiers; `flow.class_diagram` starts with `classDiagram` and has no `Name<T>`.
- `flow.analogy`: more than 5 floors, 3 gates or 4 rooms on a floor is an error; a label over 22 characters is a warning.

Metadata
- `generated_at` is required and must read as a date and time (`yyyy-MM-dd HH:mm`): a re-review picks the latest earlier report by it.

Values
- Every enum field (verdict, risk, statuses, kinds, levels, severities, gate states) must use the listed values.

Pair (`check <vi.json> --pair <en.json>`)
- Same PR number, head SHA, verdict, risk, spec items; same traceability ids/statuses/code/test; same finding ids/severity/location/confidence; same checklist kinds and statuses; same endpoints and statuses; same CI and Sonar results, test diff counts, test verdicts/items/smells, bypasses and mutation results; same benchmark numbers (digits, decimal point and sign compared, so `1,980` = `1.980` and `+2,7 điểm` = `+2.7 pt`, but `+76%` ≠ `-76%`); same code spans (paths, identifiers) in traceability, findings and test quality; same count of places to read; same re-review lists.
