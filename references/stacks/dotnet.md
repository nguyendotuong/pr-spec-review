# Stack: .NET (ASP.NET Core, EF Core, Clean Architecture / CQRS)

Detect: `*.sln`, `*.slnx` or `*.csproj` in the repo. Read together with `../checklists.md`.

## Mutation check and test review

CI runs the full suite; the review only builds the head worktree and runs single tests for the mutation check (SKILL.md Step 6).

| Purpose | Command (run in the head worktree) |
|---|---|
| Build the test project | `dotnet build <TestProject> -c Release` |
| One test | `dotnet test <TestProject> -c Release --no-build --filter "FullyQualifiedName~<Class>.<Method>"` |

- Tests that need a database or broker (Testcontainers, a shared SQL Server): run them only if they start locally on their own; otherwise the mutation check is `not_run` with the reason.
- Optional: Stryker.NET (`dotnet stryker --mutate "<file>"`), only if the repo already uses it.

Coverage bypasses to search in the diff:
- `exclusion`: `[ExcludeFromCodeCoverage]`; coverlet `<ExcludeByAttribute>`, `<ExcludeByFile>`, `<Exclude>` in a `.csproj`, `Directory.Build.props` or `.runsettings`; `sonar.coverage.exclusions` / `sonar.exclusions` in `dotnet sonarscanner begin /d:...` or the `SonarQubePrepare`/`SonarCloudPrepare` task's `extraProperties` in pipeline YAML.
- `suppression`: `// NOSONAR`, `[SuppressMessage(...)]`, `#pragma warning disable`, `dotnet_diagnostic.<id>.severity = none` in `.editorconfig`.
- `skipped_test`: `[Fact(Skip = ...)]`, `[Theory(Skip = ...)]`, NUnit/MSTest `[Ignore]`, a new `[Trait("Category", ...)]` that the pipeline's `--filter` excludes, a test project removed from the solution or the pipeline.
- `bent_expected`: changed `*.verified.*` files (Verify snapshots) or `[InlineData]` expected values next to a code change.
- `threshold_lowered`: coverlet `<Threshold>` or `/p:Threshold=` lowered.

Smells common in .NET tests:
- `weak_assert`: only `Assert.NotNull`, `Should().NotBeNull()`, `Assert.True(result.IsSuccess)` without checking the value or error.
- `mock_only`: only `mock.Verify(x => x.Save(It.IsAny<T>()))`; `It.IsAny` for the very argument the rule is about.
- `swallowed`: `async void` test methods; `Assert.ThrowsAsync` not awaited (xUnit analyzer xUnit2021); `try { act } catch { }`.
- `mirrors_impl`: expected built with the same LINQ query or mapper the handler uses.
- `flaky`: `DateTime.Now` in the test or the code instead of an injected `TimeProvider`; EF InMemory provider for queries whose behaviour depends on the real database (case sensitivity, transactions, raw SQL).

## Conventions (`kind: convention`)

- Domain references no infrastructure; Application uses repositories / UnitOfWork per the repo's convention; no EF types in API contracts.
- Handlers return `Result<T>` / `Result` where the repo uses the result pattern; no exceptions for expected business failures; responses never carry exception text.
- A validator (FluentValidation or the repo's choice) for each new command/query with input; rules match the BR / docs items.
- Constructor injection; DI registered; lifetimes correct (no scoped service captured by a singleton); outbound HTTP via `IHttpClientFactory`.
- Async end to end; `CancellationToken` last and passed on; no `.Result`, `.Wait()`, `GetAwaiter().GetResult()`; no fire-and-forget in request code.
- `ILogger<T>` with message templates (no string interpolation); no `Console.WriteLine`; no new Newtonsoft.Json where the repo uses System.Text.Json.
- Flat control flow, early return, one job per method, no magic numbers/strings, no duplicated business rule.

## Hidden bugs specific to .NET

- EF Core: optimistic concurrency token (`rowversion`, PostgreSQL `xmin`) without catching `DbUpdateConcurrencyException`; `IgnoreQueryFilters` dropping tenant/soft-delete filters; several `SaveChanges` without a transaction.
- `User.FindFirst(...)` where the claim can appear several times (`FindAll`); claims read from the request body instead of `HttpContext.User`.
- `DateTime.Now` / `DateTime` without kind in business logic; prefer the repo's clock abstraction and `DateTimeOffset`/UTC.
- `async void`; missing `await`; `Task.Run` in request code; `IMemoryCache` entries never invalidated.
- LINQ: deferred query enumerated twice; `First()` vs `FirstOrDefault()` + check; `Skip/Take` without `OrderBy`; client evaluation after `AsEnumerable()`.
- Background jobs (Hangfire, hosted services): scoped services resolved per job; retries are idempotent; exceptions not swallowed.

## Security specifics

- `AddAuthorization(o => o.FallbackPolicy = ...)` or an equivalent default; controllers/minimal APIs without `[Authorize]` or `RequireAuthorization` are deliberate (`[AllowAnonymous]`).
- Policy-based checks: `[Authorize(Policy = ...)]`, `IAuthorizationHandler`; resource-based checks via `IAuthorizationService.AuthorizeAsync(user, resource, policy)` for IDOR.
- Raw SQL via `FromSqlRaw`/`ExecuteSqlRaw` with interpolation is injection; use `FromSqlInterpolated` or parameters.
- `Html.Raw` on user input; model binding over-posting (binding entities directly).

## Performance (code reading)

- `Include` chains on collections without `AsSplitQuery`; reads without `AsNoTracking`; full entities where `Select` projection suffices.
- `ToList()` before `Where`/`Skip`/`Take`; `Count()` on large tables per request.
- `HttpClient` created per call; sync over async; large objects (≥85 KB) allocated per request (LOH).

## Design patterns usually found in .NET repos

| Pattern | Typical place | Good sign | Warning sign |
|---|---|---|---|
| CQRS + MediatR | `*Command`, `*Query`, handlers | Command changes state, query only reads | Query that writes; handler calling another handler via `Send` |
| Pipeline behavior | `IPipelineBehavior<,>` | Cross-cutting only | Business logic in a behavior |
| Repository + Unit of Work | `I*Repository`, `IUnitOfWork` | Aggregate-level methods | Exposing `IQueryable` to Application; `SaveChanges` inside a repository |
| Result pattern | `Result<T>` | Business failures as results | Mixed with exceptions for the same case |
| Options pattern | `IOptions<T>` | Validated on start | Reading `IConfiguration` strings in business code |
| Outbox / domain events | event records, outbox table | Same transaction as the state change | Publish before commit |

## Benchmark tools

| Level | Tool |
|---|---|
| Micro | BenchmarkDotNet with `[MemoryDiagnoser]` in a throwaway project in `<tmp>` referencing the project under test via a property, so the same benchmark builds against base and head: `<ProjectReference Include="$(TargetRepo)/src/<Project>/<Project>.csproj" />`, then `dotnet run -c Release -p:TargetRepo="<tmp>/review-base" -- --filter '*<Bench>*' --exporters json` (and again for head). Report `Mean` (with Error), `Allocated / op`, `Gen0/1/2 per 1k ops`; set `noise_pct` from Error/Mean. |
| DB | EF SQL from `query.ToQueryString()` in a test or EF logging (sensitive data off); plan per `../benchmarking.md`. |
| API | `dotnet run -c Release --no-launch-profile --urls http://localhost:5099` from each worktree; runtime counters during the load: `dotnet-counters collect -p <pid> --counters System.Runtime --format csv -o "<evidence>/counters-<side>.csv" --duration 00:01:00` (% time in GC, Gen2 count, allocation rate, heap size, ThreadPool queue length). Deeper: `dotnet-trace collect -p <pid> --profile gc-verbose`. |

Install (ask first): `dotnet tool install -g dotnet-counters`, `dotnet tool install -g dotnet-trace`.
