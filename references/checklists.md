# Review checklists (all stacks)

Use the items that apply to the diff. Each item becomes one row of a checklist with a `kind`: `pass`, `warn`, `fail` or `na`, with file:line evidence. Repository rules (`AGENTS.md`, `docs/rules.json`, the repo profile) override these defaults. Stack-specific items (conventions, framework pitfalls) are in `stacks/<stack>.md`; use both.

Required checklists by risk (the tool enforces them): high: `breaking`, `hidden_bugs`, `security`, `tests`; medium: `hidden_bugs`, `tests`.

## 1. Breaking changes (`kind: breaking`)

API contract (REST, gRPC, GraphQL, OpenAPI, generated clients):
- Route, verb or route parameter changed or removed.
- Response field removed, renamed, type changed, or nullability changed (nullable → non-null is safe for readers, the reverse is not).
- Request field newly required, or validation stricter than before (old clients now get 400).
- Enum value removed or renumbered; enum serialized as number vs string changed.
- Status code or error shape changed for an existing case.
- Pagination, default sort or default filter changed.
- Authentication or authorization requirement added or changed for an existing endpoint: existing clients or users without the new permission now get 401/403.

Data (migrations: Liquibase, Flyway, EF Core, DbUp, SSDT, Prisma):
- Column/table dropped or renamed without a transition step.
- `NOT NULL` added without default or backfill; type narrowed; unique constraint added on data that may have duplicates.
- Migration not reversible / no rollback; long lock on a large table.
- Schema changed at application startup instead of through the pipeline.

Events and messages (outbox, broker messages, event store):
- Event type renamed or field removed: stored or in-flight messages must still deserialize.
- Consumers in other services rely on a changed message.

Behaviour:
- Default values, rounding, time zone, sort order or state transitions changed for existing data.
- Shared method signature or semantics changed: list callers with `grep` and check each.
- Config key renamed or removed; dependency-injection registration removed.

## 2. Hidden bugs (`kind: hidden_bugs`)

- Null / empty / one element / duplicates / max value / boundary dates.
- Tenant or data scope (company, tenant, organization) taken from the request instead of the authenticated principal; a query missing the scope filter; a global filter bypassed.
- A claim, header or setting that can have several values read as if it had one (first value only).
- Soft-deleted rows read or counted; unique keys colliding with soft-deleted rows.
- Optimistic concurrency: contended row updated without handling the conflict and retrying; retry re-reads stale data.
- Transaction boundaries: several commits that can leave partial writes; message published outside the transaction of the state change.
- Idempotency: a resend or retry creates duplicates (orders, payments, stock movements, emails).
- State machine: a transition allowed from a state the spec forbids; missing check on the current state.
- Money and quantities: balance and movement not updated together; negative balance possible; rounding and scale of decimals.
- Time: local vs UTC mixed; "now" read directly in business logic; date-only values shifted by time zone.
- Async: missing await / unobserved task; exception swallowed or only logged.
- Cache: entries not evicted when the source changes; key missing the tenant or user.
- Paging without a stable order; off-by-one in ranges.
- Mapping drops a field (new property not mapped to DTO, export or projection).
- Copy-paste leftovers: wrong entity name, wrong error code, wrong permission.

## 3. Security (`kind: security`, plus `security.endpoints`)

Fill `security.endpoints` with every endpoint or route the PR adds or changes. When the PR touches authentication or authorization, list every endpoint of the affected controllers or route modules, not only the changed ones.

- Default deny: a fallback policy / `anyRequest()` rule / route guard covers endpoints that declare nothing; new endpoints are not public by accident.
- Each endpoint checks the permission the spec asks for (not just "signed in").
- Object-level access (IDOR): an id from the route or body is checked against the caller's tenant/owner before reading or changing the object.
- Privilege escalation: an endpoint that changes roles, permissions or ownership is itself restricted.
- Injection: no SQL, shell, LDAP or path built from input by string concatenation; raw SQL uses parameters.
- Output: no HTML built from input without encoding; no `dangerouslySetInnerHTML`/`v-html`/`Html.Raw` on user data.
- Secrets and personal data: not logged, not returned in errors, not in client bundles or URLs.
- Files and URLs from input: path traversal, size limits, content type, SSRF on server-side fetches.
- CORS, CSRF and cookie flags unchanged or deliberately changed.
- New dependencies: known vulnerabilities and license (CI and dependency scanning cover the author side; note anything they missed).

## 4. Deployment and rollback (`kind: deploy`, plus `deploy.steps` and `deploy.rollback`)

Ask: what happens to existing data, users and clients on the first request after this deploys?
- Order: migrations before or after the app; another service or the frontend must deploy first.
- Backfill or seed: new required data for existing rows/users (roles, defaults, mappings) exists after deploy.
- Old and new versions side by side (rolling deploy): old code still works on the new schema and messages.
- Configuration and secrets: new keys have defaults or are set in every environment; names match the code.
- Feature flag: risky behaviour can be switched off without a redeploy, if the repo uses flags.
- Rollback: how to undo; what cannot be undone (dropped column, sent emails, data rewritten by a migration).
- Observability: the new path logs enough to diagnose a failure in production; errors are not swallowed.

## 5. Performance (`kind: performance`, reading the code)

- N+1: a query or remote call inside a loop.
- Loading full objects or whole tables when a projection, paging or a limit is enough.
- Unbounded query on a growing table.
- New filter, join or sort column without an index (check the migration for indexes).
- Count plus page query on every request of a large table.
- Hot-row contention: many writers on one balance/counter row; long transactions holding locks.
- Blocking calls on async paths; clients created per call; large payloads serialized repeatedly.
- Caching added without invalidation, or cache key missing tenant/user.

## 6. Tests (`kind: tests`, plus `test_quality`)

CI and Sonar already prove the tests run and the coverage gate holds. This section is about what they cannot see: whether each test would fail if the behaviour were wrong. Judge every added or modified test (SKILL.md Step 6).

Checklist rows (`kind: tests`):
- Each AC/BR marked done has a test with verdict `proves`; the mutation check confirms it on high-risk paths.
- Filters, permissions and scopes have a test for what must NOT appear or must be rejected.
- Edge cases from section 2 that the change touches are covered (empty, zero, null, boundary, duplicate, concurrent).
- Expected values come from the ticket or docs (an amount, a status, a message), not from running the code and copying its output.
- No coverage bypass in the diff, or each one has a stated reason (section 6.2).
- Tests do not depend on order, time of day, the machine's time zone or shared external state.

### 6.1 Smells (`test_quality.tests[].smells`)

| Smell | What it looks like | Why it fails to prove anything |
|---|---|---|
| `no_assert` | The test calls the code and asserts nothing, or only `Assert.True(true)` | Passes for any result; exists to raise coverage |
| `weak_assert` | Only not-null, `count > 0`, "does not throw", "was rendered" | A wrong value with the right shape still passes |
| `mirrors_impl` | Expected value computed with the same formula, helper or query as the code under test | A bug in the formula is copied into the expectation |
| `mock_only` | Asserts what a mock was set up to return, or only that a mock was called (`Verify`, `verify`, `toHaveBeenCalled`) with any arguments | Tests the mock setup, not the code's decision |
| `wrong_target` | The name says one rule, the asserts check another (`Rejects_zero_quantity` asserts only the status code of a valid request) | The named rule is untested while the report says it is |
| `happy_path_only` | One valid input; no negative, boundary or "must NOT appear" case | Most spec rules are about what is rejected or hidden |
| `expected_not_from_spec` | Magic numbers that match the code's output but not the ticket (e.g. 1,234.57 where the ticket says round down) | Locks in the current behaviour, right or wrong |
| `trivial` | Getter/setter, DTO, constructor, enum or mapping-by-convention tests | Adds coverage on code with no logic |
| `flaky` | Depends on `now`, randomness, ordering, sleeps, a shared database or network | Passes or fails for reasons unrelated to the change |
| `swallowed` | `try/catch` around the act or assert, a missing `await`, an assertion in a callback that never runs | The test cannot fail |

`no_assert`, `mirrors_impl`, `mock_only`, `wrong_target`, `trivial` and `swallowed` disqualify a test from `proves`. `weak_assert`, `happy_path_only`, `expected_not_from_spec` and `flaky` usually make it `weak`; a test can still be `proves` with `happy_path_only` when another test covers the negative case.

Verdict:
- `proves`: it would fail if the rule were broken, and its expected values come from the ticket or docs.
- `weak`: it checks the right thing too loosely, or misses the cases that matter (negative, boundary, "must NOT appear").
- `useless`: it cannot fail for a wrong result; it only adds coverage.

### 6.2 Coverage bypasses (`test_quality.bypasses`)

Search the diff, including build files, pipeline YAML and Sonar settings (syntax per stack in `stacks/<stack>.md`):
- `exclusion`: new coverage exclusions (Sonar, the coverage tool, an attribute or annotation on code).
- `suppression`: `NOSONAR`, suppressed analyzer or lint rules on the changed code.
- `skipped_test`: a test newly skipped, ignored, filtered out by category, or a test project dropped from the pipeline.
- `deleted_test`: a test removed while the code it covered still exists.
- `bent_expected`: an existing test's expected value, snapshot or approved file changed to match new behaviour the ticket does not ask for.
- `threshold_lowered`: a coverage threshold or quality gate condition lowered in the repo.

Justified examples: generated code, a test replaced by a better one in the same PR, a behaviour change the ticket asks for. Write the reason in `note`. Anything else is a `major` finding (a `blocker` when it hides an untested risky path).

### 6.3 Mutation check (`test_quality.mutation_checks`)

High-risk PRs, up to 3 `done` items on the riskiest paths. It runs the PR's code: SKILL.md Step 3 says when that is allowed.

1. Needs a local clone; without one, each row is `not_run` with the reason in `note`.
2. Fetch the PR head (`git-hosts.md`), then `git worktree add "<tmp>/review-head" <head-sha>`. Never edit or run tests in the user's working tree.
3. For each item: make the smallest change that breaks its rule (remove the filter, invert the check, skip the call, return early), run only that item's test (stack file: "One test"), record `killed` (the test failed) or `survived`, then restore with `git -C "<tmp>/review-head" checkout -- <file>`. Save the output to `evidence/<sha7>/`.
4. Survived: the item becomes `partial`, the test `weak` or `useless`, and a `major` finding of category `Test`.
5. A test that needs a database, broker or browser not available locally: `not_run` with the reason. Never point a test at a shared or production environment.
6. Remove the worktree at the end: `git worktree remove --force "<tmp>/review-head"`.

## 7. Design patterns

Name the patterns the change uses, judge them against the rest of the codebase (`ok | warn | bad`), and compare with one or two existing examples in the repo. Typical patterns per stack are in `stacks/<stack>.md`. General warning signs:
- God object / god handler / god component with many responsibilities.
- Service locator in business code.
- Business logic in controllers, views or UI components.
- Static mutable state; hidden behaviour in decorators, interceptors or middleware.

## 8. SOLID (`kind: solid`)

Judge only the types the PR adds or changes. Every `warn` or `fail` needs file:line and a concrete consequence (what becomes hard to change or test), not a principle name alone.

| Principle | Check | Typical violation |
|---|---|---|
| S: Single responsibility | A class/handler/component does one use case; one reason to change. | Validates, calculates, persists, notifies and maps in one place; constructor with more than ~5 dependencies; component that fetches, transforms and renders unrelated things. |
| O: Open/closed | A new variant means a new class/module, not editing a `switch`. | `switch`/`if` chain on a type the PR extends again; flag parameters that change behaviour. |
| L: Liskov substitution | Every implementation honours the contract. | Implementation throws "not supported"; override ignores the base's tenant or soft-delete rule. |
| I: Interface segregation | Interfaces/props are small and used whole. | New method on a wide interface that every fake must implement; component with 20 optional props. |
| D: Dependency inversion | Business code depends on abstractions it owns. | Business code using the database client, HTTP client, clock or file system directly; `new` of a service inside business code. |

Do not flag:
- A simple class that follows the codebase's existing style, just because an abstraction is possible.
- An interface with one implementation, when the codebase uses that convention for testing.
- Small, local duplication that would need a premature abstraction to remove.

## 9. Pattern suggestions

Suggest a pattern only when the diff shows the problem it solves. Each suggestion names the location, the current problem, the pattern, the benefit and the cost, and `now` (this PR) or `later` (follow-up ticket).

| Signal in the diff | Suggest |
|---|---|
| `switch` on a type/enum that this PR extends again | Strategy (+ registration or a factory) |
| Same filter logic copied across queries | Specification, or a shared query helper |
| Same rule validated in several places | Move the rule into the domain object / value object, or a shared validator |
| Primitive values with rules (quantity + unit, date range, money) | Value object |
| Cross-cutting code (logging, transaction, retry) repeated | Pipeline/middleware/interceptor or decorator |
| Side effects called directly after save | Domain event + outbox |
| Object built in many steps with optional parts | Builder |
| Complex `if` tree evaluating rules | Composite / interpreter over a rule tree |
| Cache filled but never evicted on change | Event-driven eviction or a shorter, explicit TTL agreed in the spec |

Prefer `later` when the change is large, touches code outside the PR, or the problem has appeared only once. Never suggest a pattern the codebase does not already use without saying so and giving the cost.
