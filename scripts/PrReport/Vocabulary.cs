namespace PrReport;

public static class Vocabulary
{
    public static readonly string[] Verdicts = ["ready", "changes", "blocked"];
    public static readonly string[] Risks = ["high", "medium", "low"];
    public static readonly string[] Hosts = ["github", "azure-devops"];
    public static readonly string[] TraceStatuses = ["done", "partial", "missing", "contradicts", "later"];
    public static readonly string[] CheckStatuses = ["pass", "warn", "fail", "na"];
    public static readonly string[] Assessments = ["ok", "warn", "bad"];
    public static readonly string[] Severities = ["blocker", "major", "minor"];
    public static readonly string[] GateStates = ["existing", "new", "changed", "removed"];
    public static readonly string[] ComponentChanges = ["new", "modified", "removed"];
    public static readonly string[] Timings = ["now", "later"];
    public static readonly string[] CiStatuses = ["passed", "failed", "pending", "none"];
    public static readonly string[] SonarGates = ["passed", "failed", "none"];
    public static readonly string[] TestVerdicts = ["proves", "weak", "useless"];
    public static readonly string[] BypassKinds = ["exclusion", "suppression", "skipped_test", "deleted_test", "bent_expected", "threshold_lowered"];
    public static readonly string[] MutationResults = ["killed", "survived", "not_run"];

    public static readonly string[] TestSmells =
    [
        "no_assert", "weak_assert", "mirrors_impl", "mock_only", "wrong_target",
        "happy_path_only", "expected_not_from_spec", "trivial", "flaky", "swallowed",
    ];

    // A test with one of these cannot prove anything, whatever else it does.
    public static readonly string[] DisqualifyingSmells = ["no_assert", "mirrors_impl", "mock_only", "wrong_target", "trivial", "swallowed"];
    public static readonly string[] BenchmarkLevels = ["micro", "db", "api", "bundle", "web"];
    public static readonly string[] MetricVerdicts = ["better", "same", "worse"];

    public static readonly string[] ChecklistKinds =
        ["convention", "breaking", "hidden_bugs", "security", "deploy", "tests", "solid", "performance", "other"];

    public const string OwnSource = "pr-spec-review";
    public static readonly string[] FindingSources = [OwnSource, "code-review"];
}
