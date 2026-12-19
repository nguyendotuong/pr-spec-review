namespace PrReport;

// Property names map to snake_case JSON (see ReportJson). Field meanings: references/report-schema.md.

public sealed record Report
{
    public string? Lang { get; init; }
    public string? GeneratedAt { get; init; }
    public List<string> Stack { get; init; } = [];
    public PullRequest Pr { get; init; } = new();
    public Ticket? Ticket { get; init; }
    public List<string> Docs { get; init; } = [];
    public string? Verdict { get; init; }
    public string? VerdictReason { get; init; }
    public string? Risk { get; init; }
    public ReReview? ReReview { get; init; }
    public List<string> SpecItems { get; init; } = [];
    public SpecSummary? SpecSummary { get; init; }
    public List<string> SpecGaps { get; init; } = [];
    public List<TraceItem> Traceability { get; init; } = [];
    public List<string> OutOfScopeChanges { get; init; } = [];
    public TestQuality? TestQuality { get; init; }
    public Flow? Flow { get; init; }
    public List<PatternUse> Patterns { get; init; } = [];
    public List<PatternSuggestion> PatternSuggestions { get; init; } = [];
    public Security? Security { get; init; }
    public Deploy? Deploy { get; init; }
    public Performance? Performance { get; init; }
    public List<Checklist> Checklists { get; init; } = [];
    public List<Finding> Findings { get; init; } = [];
    public List<string> HumanMustCheck { get; init; } = [];
    public string? ApprovalNote { get; init; }
}

public sealed record PullRequest
{
    public int Number { get; init; }
    public string? Title { get; init; }
    public string? Url { get; init; }
    public string? Author { get; init; }
    public string? Base { get; init; }
    public string? Head { get; init; }
    public string? HeadSha { get; init; }
    public string? Host { get; init; }
    public string? RepoUrl { get; init; }
    public int? Files { get; init; }
    public int? Additions { get; init; }
    public int? Deletions { get; init; }
}

public sealed record Ticket
{
    public string? Key { get; init; }
    public string? Url { get; init; }
}

public sealed record ReReview
{
    public string? PreviousSha { get; init; }
    public string? PreviousReport { get; init; }
    public List<string> Resolved { get; init; } = [];
    public List<string> StillOpen { get; init; } = [];
    public List<string> New { get; init; } = [];
    public string? Note { get; init; }
}

public sealed record SpecSummary
{
    public string? Goal { get; init; }
    public List<string> Scope { get; init; } = [];
    public List<string> OutOfScope { get; init; } = [];
}

public sealed record TraceItem
{
    public string? Id { get; init; }
    public string? Requirement { get; init; }
    public string? Code { get; init; }
    public string? Test { get; init; }
    public string? Status { get; init; }
    public string? Note { get; init; }
}

// CI and Sonar already build, test and measure coverage; this section judges whether the tests prove the spec.
public sealed record TestQuality
{
    public CiStatus? Ci { get; init; }
    public SonarStatus? Sonar { get; init; }
    public TestDiff? Diff { get; init; }
    public List<TestReview> Tests { get; init; } = [];
    public List<CoverageBypass> Bypasses { get; init; } = [];
    public List<MutationCheck> MutationChecks { get; init; } = [];
    public string? Note { get; init; }
}

public sealed record CiStatus
{
    public string? Status { get; init; }
    public string? Url { get; init; }
    public string? Summary { get; init; }
}

public sealed record SonarStatus
{
    public string? Gate { get; init; }
    public string? NewCoverage { get; init; }
    public string? Url { get; init; }
    public string? Summary { get; init; }
}

public sealed record TestDiff
{
    public int Added { get; init; }
    public int Modified { get; init; }
    public int Deleted { get; init; }
    public int Skipped { get; init; }
}

public sealed record TestReview
{
    public string? Name { get; init; }
    public List<string> Items { get; init; } = [];
    public string? Verdict { get; init; }
    public List<string> Smells { get; init; } = [];
    public string? Evidence { get; init; }
    public string? Finding { get; init; }
    public string? Note { get; init; }
}

public sealed record CoverageBypass
{
    public string? Kind { get; init; }
    public string? Location { get; init; }
    public string? Change { get; init; }
    public bool Justified { get; init; }
    public string? Finding { get; init; }
    public string? Note { get; init; }
}

public sealed record MutationCheck
{
    public string? Item { get; init; }
    public string? Change { get; init; }
    public string? Test { get; init; }
    public string? Result { get; init; }
    public string? Evidence { get; init; }
    public string? Note { get; init; }
}

public sealed record Flow
{
    public string? Description { get; init; }
    public Analogy? Analogy { get; init; }
    public List<Component> Components { get; init; } = [];
    public string? Sequence { get; init; }
    public string? ClassDiagram { get; init; }
}

public sealed record Analogy
{
    public string? Title { get; init; }
    public string? Summary { get; init; }
    public Building? Before { get; init; }
    public Building? After { get; init; }
    public List<AnalogyMapping> Mapping { get; init; } = [];
}

public sealed record Building
{
    public string? Caption { get; init; }
    public string? EndText { get; init; }
    public List<Floor> Floors { get; init; } = [];
}

public sealed record Floor
{
    public string? Label { get; init; }
    public List<Gate> Gates { get; init; } = [];
    public List<string> Rooms { get; init; } = [];
}

public sealed record Gate
{
    public string? Label { get; init; }
    public string? State { get; init; }
    public string? Result { get; init; }
    public bool Blocked { get; init; }
}

public sealed record AnalogyMapping
{
    public string? Real { get; init; }
    public string? Code { get; init; }
    public string? State { get; init; }
}

public sealed record Component
{
    public string? Name { get; init; }
    public string? Layer { get; init; }
    public string? Role { get; init; }
    public string? Change { get; init; }
}

public sealed record PatternUse
{
    public string? Name { get; init; }
    public string? Where { get; init; }
    public string? Assessment { get; init; }
    public string? Note { get; init; }
}

public sealed record PatternSuggestion
{
    public string? Where { get; init; }
    public string? Problem { get; init; }
    public string? Pattern { get; init; }
    public string? Why { get; init; }
    public string? Timing { get; init; }
}

public sealed record Security
{
    public List<EndpointCheck> Endpoints { get; init; } = [];
    public string? Note { get; init; }
}

public sealed record EndpointCheck
{
    public string? Endpoint { get; init; }
    public string? Protection { get; init; }
    public string? Scope { get; init; }
    public string? Status { get; init; }
    public string? Evidence { get; init; }
}

public sealed record Deploy
{
    public List<string> Steps { get; init; } = [];
    public string? Rollback { get; init; }
    public string? Note { get; init; }
}

public sealed record Performance
{
    public string? MethodNote { get; init; }
    public string? Environment { get; init; }
    public List<Benchmark> Benchmarks { get; init; } = [];
    public List<string> Notes { get; init; } = [];
    public List<string> Suggested { get; init; } = [];
}

public sealed record Benchmark
{
    public string? Scenario { get; init; }
    public string? Level { get; init; }
    public string? Tool { get; init; }
    public string? Method { get; init; }
    public int? Runs { get; init; }
    public double? NoisePct { get; init; }
    public bool Measured { get; init; }
    public List<string> Evidence { get; init; } = [];
    public List<Metric> Metrics { get; init; } = [];
    public string? Note { get; init; }
}

public sealed record Metric
{
    public string? Name { get; init; }
    public string? Base { get; init; }
    public string? Head { get; init; }
    public string? Delta { get; init; }
    public string? Verdict { get; init; }
    public double? NoisePct { get; init; }
}

public sealed record Checklist
{
    public string? Kind { get; init; }
    public string? Title { get; init; }
    public List<ChecklistItem> Items { get; init; } = [];
}

public sealed record ChecklistItem
{
    public string? Check { get; init; }
    public string? Status { get; init; }
    public string? Evidence { get; init; }
}

public sealed record Finding
{
    public string? Id { get; init; }
    public string? Severity { get; init; }
    public string? Category { get; init; }
    public string? Location { get; init; }
    public string? Issue { get; init; }
    public string? Fix { get; init; }
    public int? Confidence { get; init; }
    public string? Source { get; init; }
    public string? Comment { get; init; }
}
