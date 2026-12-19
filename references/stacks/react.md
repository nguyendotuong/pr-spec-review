# Stack: React (TypeScript; Vite, Next.js or Create React App)

Detect: `package.json` with `react` in dependencies. Read together with `../checklists.md`. Use the package manager of the lock file: `pnpm-lock.yaml` → `pnpm`, `yarn.lock` → `yarn`, `package-lock.json` → `npm`. Install with the lock file only (`npm ci`, `pnpm install --frozen-lockfile`, `yarn install --immutable`).

"Layers" in the flow step are: route/page → container component → hooks (state, data fetching) → API client → backend endpoint. The sequence diagram ends at the HTTP call; the backend is a participant, not traced inside.

## Mutation check and test review

CI runs type check, lint, build and the full suite; the review only runs single tests in the head worktree for the mutation check (SKILL.md Step 6). Install dependencies there first with the repo's lock file (`npm ci`, `pnpm install --frozen-lockfile` or `yarn install --immutable`).

| Purpose | Command |
|---|---|
| One test | `npx vitest run <file> -t "<name>"` or `npx jest <file> -t "<name>"` |

- End-to-end tests (Playwright, Cypress) need a running backend: the mutation check is `not_run` unless the repo starts everything locally with one command.
- Optional: StrykerJS (`npx stryker run --mutate "<file>"`), only if the repo already uses it.

Coverage bypasses to search in the diff:
- `exclusion`: `/* istanbul ignore next */`, `/* istanbul ignore file */`, `/* c8 ignore next */`, `/* v8 ignore next */`; Vitest `coverage.exclude`, Jest `coveragePathIgnorePatterns` or a narrower `collectCoverageFrom`; `sonar.coverage.exclusions` in `sonar-project.properties`.
- `suppression`: `// NOSONAR`; `eslint-disable` for test rules such as `jest/expect-expect`, `vitest/expect-expect`, `jest/no-disabled-tests`.
- `skipped_test`: `it.skip`, `describe.skip`, `xit`, `xdescribe`, `test.todo`; an `.only` left in (every other test in the file stops running); `--passWithNoTests` added to the test script.
- `bent_expected`: `__snapshots__/*.snap` regenerated next to a behaviour change; changed MSW handlers or fixtures that make an assertion pass.
- `threshold_lowered`: Jest `coverageThreshold` or Vitest `coverage.thresholds` lowered.

Smells common in React tests:
- `no_assert`: `render(<Page />)` with no `expect`; `waitFor(() => {})` with nothing inside.
- `weak_assert`: `expect(container).toBeTruthy()`; `toBeInTheDocument()` on an element that is always rendered; snapshot-only tests for a component whose behaviour is the AC.
- `swallowed`: missing `await` on `findBy*`, `userEvent` or `waitFor` so the test ends before the update; assertions inside a `.then` that never runs.
- `mock_only`: mocking the module under test, or the hook whose logic is the AC, then asserting the mocked value is shown.
- `wrong_target`: a test named after a permission or validation rule that only checks the happy render.

## Conventions (`kind: convention`)

- Function components and hooks; no new class components unless the repo still uses them.
- TypeScript strict: no new `any`, no `@ts-ignore` without a reason; API types generated from the backend contract (OpenAPI) when the repo does that.
- Server state through the repo's data layer (React Query/SWR/RTK Query/loaders); no hand-written fetch-in-`useEffect` where a data layer exists.
- No derived state copied into `useState`; state lives in the lowest common owner.
- Effects only synchronise with external systems; every subscription/timer/listener is cleaned up.
- Stable `key`s from data, not array indexes, for lists that change.
- Text through the repo's i18n; no hard-coded user-facing strings if i18n is in place.
- Accessibility: labels for inputs, buttons are `<button>`, keyboard reachable, roles/aria only when needed.
- Styling follows the repo's system (CSS modules, Tailwind, styled-components, design-system components).

## Hidden bugs specific to React

- Stale closures: callbacks/effects reading old props or state; missing or wrong dependency arrays; effects that loop.
- Race conditions: responses arriving out of order overwrite newer data; no `AbortController` or ignore flag on unmount/param change.
- Double submit: buttons not disabled while a mutation runs; optimistic updates without rollback on error.
- Controlled/uncontrolled input switch (`value` undefined then defined).
- Dates and numbers formatted with the browser locale/time zone where the spec says otherwise.
- Optional chaining hiding missing data that should be an error state; loading/empty/error states not handled.
- Next.js: server/client boundary (`"use client"`), hydration mismatches, secrets used in client components, caching of `fetch` in server components.
- StrictMode double-invoking effects exposes non-idempotent effects.
- `localStorage`/`sessionStorage` shape changed without migration of stored values.

## Security specifics

- Authorization in the UI (route guards, hidden buttons) is convenience only: the backend must enforce it. When the PR hides a feature by role, check the matching backend endpoint is protected (or list it in `human_must_check`).
- XSS: `dangerouslySetInnerHTML`, `href`/`src` from user data (`javascript:` URLs), markdown rendered without sanitising.
- Tokens: not in `localStorage` if the repo uses cookies; never in URLs; refresh logic does not loop.
- Secrets: anything in `VITE_*`, `NEXT_PUBLIC_*`, `REACT_APP_*` is public; no API keys there.
- Open redirects from `?returnUrl=`; third-party scripts added without review; CSP changes.

## Breaking changes specific to the frontend

- Route paths renamed or removed (bookmarks, deep links, emails linking to the app).
- Backend contract: the PR assumes an API change that is not yet deployed (deployment order, see `deploy.steps`).
- Stored client state (`localStorage`, IndexedDB, cookies) read in a new shape.
- Shared component props changed: list usages with `grep` and check each.

## Performance (code reading)

- New heavy dependency or whole-library import (`import _ from 'lodash'`, icon packs, date libraries) instead of a per-function import.
- Routes or heavy components not code-split (`lazy`, dynamic `import()`) when the repo splits others.
- Re-renders: new object/array/function props on every render passed to memoized children; context value recreated each render; large lists without virtualization.
- Images without size/lazy loading; layout shift from late-loading content.
- Data fetched in a waterfall (child waits for parent) where it could be parallel.

## Design patterns usually found in React repos

| Pattern | Typical place | Good sign | Warning sign |
|---|---|---|---|
| Custom hooks | `use*.ts` | Reusable logic, no JSX | Hook that renders or does unrelated things |
| Container / presentational | page vs. UI components | UI components get data via props | Fetching inside leaf UI components |
| Compound components | design system | Flexible composition | Prop explosion instead |
| Context | providers | Rarely-changing global values | High-frequency state in context (re-renders everything) |
| Feature folders | `features/<name>` | Code for one feature together | Cross-feature imports of internals |

## Benchmark tools

| Level | Tool |
|---|---|
| Bundle | Production build in each worktree, then compare total and per-chunk gzip size (Vite: `npx vite build` output or `rollup-plugin-visualizer` JSON; Next.js: the route size table of `next build`; generic: `npx source-map-explorer 'dist/**/*.js' --json`). Deterministic: one run is enough; noise threshold 1%. |
| Web | Lighthouse CLI against the local preview build (`npm run preview` / `next start`) with the API mocked or a local backend: `npx lighthouse http://localhost:4173/<route> --output=json --output-path=<evidence>/lh-<side>-<n>.json --only-categories=performance`, 3-5 runs, median of LCP, TBT (lab proxy for INP), CLS and score. Noise threshold 10%. |
| Micro | `vitest bench` for pure functions (formatters, reducers, selectors) the PR changes in a hot path; React Profiler (`<Profiler onRender>`) in a test for render counts/time of a changed component. |
