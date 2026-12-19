namespace PrReport.Tests;

internal static class TestReports
{
    // Smallest report that satisfies every rule for a high-risk, ready PR.
    public static Report ValidHighRisk() => new()
    {
        Lang = "en",
        GeneratedAt = "2026-12-19 09:30",
        Stack = ["dotnet"],
        Pr = new PullRequest
        {
            Number = 512, Title = "feat(auth): RBAC", Url = "https://github.com/org/repo/pull/512",
            HeadSha = "9f8e7d6c5b4a3f2e", Host = "github", Base = "dev", Head = "feat/PROJ-210-rbac",
        },
        Ticket = new Ticket { Key = "PROJ-210" },
        Verdict = "ready",
        Risk = "high",
        SpecItems = ["AC-1", "AC-2"],
        Traceability = [Trace("AC-1"), Trace("AC-2")],
        TestQuality = new TestQuality
        {
            Ci = new CiStatus { Status = "passed" },
            Sonar = new SonarStatus { Gate = "passed", NewCoverage = "87%" },
            Tests = [Proves("HandlerTests.Returns_403", "AC-1"), Proves("QueryTests.Hides_other_tenants", "AC-2")],
            MutationChecks = [new MutationCheck { Item = "AC-1", Change = "Always succeed", Test = "`HandlerTests.Returns_403`", Result = "killed" }],
        },
        Checklists = [Checklist("breaking"), Checklist("hidden_bugs"), Checklist("security"), Checklist("tests")],
        Deploy = new Deploy { Steps = ["Run migrations before the app"], Rollback = "Redeploy the previous build." },
        HumanMustCheck = ["`src/Auth/PermissionCache.cs:22`", "`src/Queries/OrderQueries.cs:48`"],
        ApprovalNote = "CI and the Sonar gate pass; every AC has a test that proves it, AC-1 confirmed by a mutation check.",
    };

    // Every section filled, to make sure rendering touches every label in both languages.
    public static Report Full() => ValidHighRisk() with
    {
        Verdict = "changes",
        ApprovalNote = null,
        Docs = ["AUTH-01 §4"],
        ReReview = new ReReview { PreviousSha = "4c3b2a1d0e", PreviousReport = "4c3b2a1.en.html", Resolved = ["F-4"], StillOpen = ["F-1"], New = ["F-2"] },
        SpecSummary = new SpecSummary { Goal = "Add RBAC.", Scope = ["Policies"], OutOfScope = ["Role screen"] },
        SpecGaps = ["Is the cache TTL configurable?"],
        OutOfScopeChanges = ["Renamed `X` to `Y`"],
        TestQuality = new TestQuality
        {
            Ci = new CiStatus { Status = "passed", Url = "https://github.com/org/repo/actions/runs/1" },
            Sonar = new SonarStatus { Gate = "passed", NewCoverage = "91%", Url = "https://sonar.example.com/dashboard?id=repo&pullRequest=512", Summary = "0 new issues" },
            Diff = new TestDiff { Added = 4, Modified = 1, Deleted = 1, Skipped = 1 },
            Tests =
            [
                Proves("HandlerTests.Returns_403", "AC-1"),
                Proves("QueryTests.Hides_other_tenants", "AC-2"),
                new TestReview { Name = "AdminTests.Can_approve", Items = ["AC-2"], Verdict = "weak", Smells = ["happy_path_only", "expected_not_from_spec"], Evidence = "`tests/AdminTests.cs:15`" },
                new TestReview { Name = "CacheTests.Get_returns_value", Items = ["AC-1"], Verdict = "useless", Smells = ["mock_only", "no_assert"], Evidence = "`tests/CacheTests.cs:9`", Finding = "F-1" },
                new TestReview { Name = "RoleDtoTests.Properties", Verdict = "useless", Smells = ["trivial"], Finding = "F-2" },
            ],
            Bypasses =
            [
                new CoverageBypass { Kind = "exclusion", Location = "`sonar-project.properties:4`", Change = "Excludes `src/Auth/**`", Finding = "F-1" },
                new CoverageBypass { Kind = "skipped_test", Location = "`tests/LegacyTests.cs:20`", Change = "`[Fact(Skip = ...)]`", Justified = true, Note = "Covered by the new handler tests." },
            ],
            MutationChecks = [new MutationCheck { Item = "AC-1", Change = "Always succeed", Test = "`Returns_403`", Result = "killed", Evidence = "evidence/mutation-AC-1.log" }],
            Note = "Tests were read, not re-run: CI already runs them.",
        },
        Flow = new Flow
        {
            Description = "Request passes the handler.",
            Components = [new Component { Name = "`PermissionAuthorizationHandler`", Layer = "API", Role = "Checks", Change = "new" }],
            Sequence = "sequenceDiagram\n  A->>B: call",
            ClassDiagram = "classDiagram\n  class A",
            Analogy = new Analogy
            {
                Title = "Building",
                Summary = "Guards on each floor.",
                Before = new Building { Caption = "Before", Floors = [new Floor { Label = "Gate", Gates = [new Gate { Label = "ID", State = "existing" }] }] },
                After = new Building { Caption = "After", EndText = "Stopped", Floors = [new Floor { Label = "Gate", Gates = [new Gate { Label = "Permit", State = "new", Blocked = true }] }] },
                Mapping = [new AnalogyMapping { Real = "Permit", Code = "`[Authorize]`", State = "new" }],
            },
        },
        Patterns = [new PatternUse { Name = "Policy", Where = "`Handler`", Assessment = "ok", Note = "Fits." }],
        PatternSuggestions = [new PatternSuggestion { Where = "`src/Auth/PermissionCache.cs:22`", Problem = "No eviction", Pattern = "Domain event", Why = "Instant", Timing = "now" }],
        Security = new Security
        {
            Note = "All endpoints listed.",
            Endpoints = [new EndpointCheck { Endpoint = "GET /api/x", Protection = "`[Authorize(Policy)]`", Scope = "Tenant", Status = "pass", Evidence = "`src/Api/XController.cs:10`" }],
        },
        Performance = new Performance
        {
            MethodNote = "k6", Environment = "Laptop",
            Benchmarks =
            [
                new Benchmark
                {
                    Scenario = "GET /api/x", Level = "api", Tool = "k6", Method = "50 VU", Runs = 3, Measured = true, Evidence = ["evidence/k6.json"],
                    Metrics = [new Metric { Name = "p95", Base = "41 ms", Head = "72 ms", Delta = "+76%", Verdict = "worse" }],
                },
            ],
            Notes = ["Seq scan"], Suggested = ["Re-measure"],
        },
        Checklists =
        [
            Checklist("convention"), Checklist("breaking"), Checklist("hidden_bugs"), Checklist("security"), Checklist("tests"),
            Checklist("solid"), Checklist("deploy"), Checklist("performance"), Checklist("other"),
        ],
        Findings =
        [
            new Finding { Id = "F-1", Severity = "blocker", Category = "Spec", Location = "src/Auth/PermissionCache.cs:22", Issue = "No eviction", Fix = "Evict", Confidence = 95, Source = "pr-spec-review", Comment = "Please evict the cache." },
            new Finding { Id = "F-2", Severity = "minor", Category = "Convention", Location = "`src/A.cs:3`", Issue = "Naming", Fix = "Rename", Confidence = 85, Source = "pr-spec-review" },
        ],
    };

    public static TestReview Proves(string name, string item) =>
        new() { Name = name, Items = [item], Verdict = "proves", Evidence = "`tests/HandlerTests.cs:12`" };

    public static TraceItem Trace(string id, string status = "done") =>
        new() { Id = id, Requirement = "Requirement", Code = "`src/Auth/Handler.cs:10`", Test = "`HandlerTests.Works`", Status = status };

    public static Checklist Checklist(string kind) =>
        new() { Kind = kind, Items = [new ChecklistItem { Check = "Check", Status = "pass", Evidence = "`src/A.cs:1`" }] };
}
