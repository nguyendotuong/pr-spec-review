using System.Text.RegularExpressions;

namespace PrReport;

// The English report is a translation of the Vietnamese one: facts (ids, statuses, numbers, locations) must not drift.
public static partial class ParityValidator
{
    public static IReadOnlyList<ValidationIssue> Compare(Report first, Report second)
    {
        var issues = new IssueList();
        Same(issues, "pr.number", first.Pr.Number, second.Pr.Number);
        Same(issues, "pr.head_sha", first.Pr.HeadSha, second.Pr.HeadSha);
        Same(issues, "verdict", first.Verdict, second.Verdict);
        Same(issues, "risk", first.Risk, second.Risk);
        SameList(issues, "spec_items", first.SpecItems, second.SpecItems);
        SameList(issues, "traceability", Facts(first.Traceability, TraceFacts), Facts(second.Traceability, TraceFacts));
        SameList(issues, "findings", Facts(first.Findings, FindingFacts), Facts(second.Findings, FindingFacts));
        SameList(issues, "checklists", Facts(first.Checklists, ChecklistFacts), Facts(second.Checklists, ChecklistFacts));
        SameList(issues, "security.endpoints", Facts(first.Security?.Endpoints, e => $"{e.Endpoint}|{e.Status}"),
            Facts(second.Security?.Endpoints, e => $"{e.Endpoint}|{e.Status}"));
        SameList(issues, "test_quality", TestQualityFacts(first.TestQuality), TestQualityFacts(second.TestQuality));
        SameList(issues, "performance.benchmarks", Facts(first.Performance?.Benchmarks, BenchmarkFacts),
            Facts(second.Performance?.Benchmarks, BenchmarkFacts));
        Same(issues, "human_must_check (count)", first.HumanMustCheck.Count, second.HumanMustCheck.Count);
        SameList(issues, "re_review", ReReviewFacts(first.ReReview), ReReviewFacts(second.ReReview));
        return issues;
    }

    private static string TraceFacts(TraceItem t) => $"{t.Id}|{t.Status}|{Code(t.Code)}|{Code(t.Test)}";

    private static string FindingFacts(Finding f) => $"{f.Id}|{f.Severity}|{Code(f.Location)}|{f.Confidence}";

    private static string ChecklistFacts(Checklist c) => $"{c.Kind}|{string.Join(",", c.Items.Select(i => i.Status))}";

    private static string BenchmarkFacts(Benchmark b) =>
        $"{b.Level}|{b.Measured}|{b.Runs}|" + string.Join(";", b.Metrics.Select(m =>
            $"{Numbers(m.Base)}/{Numbers(m.Head)}/{Numbers(m.Delta)}/{m.Verdict}"));

    private static List<string> TestQualityFacts(TestQuality? tq)
    {
        if (tq is null) return [];
        List<string> facts = [$"ci|{tq.Ci?.Status}", $"sonar|{tq.Sonar?.Gate}|{Numbers(tq.Sonar?.NewCoverage)}"];
        if (tq.Diff is { } d) facts.Add($"diff|{d.Added}|{d.Modified}|{d.Deleted}|{d.Skipped}");
        facts.AddRange(tq.Tests.Select(t =>
            $"test|{Code(t.Name)}|{string.Join(",", t.Items)}|{t.Verdict}|{string.Join(",", t.Smells)}|{Code(t.Evidence)}|{t.Finding}"));
        facts.AddRange(tq.Bypasses.Select(b => $"bypass|{b.Kind}|{Code(b.Location)}|{b.Justified}|{b.Finding}"));
        facts.AddRange(tq.MutationChecks.Select(m => $"mutation|{m.Item}|{m.Result}"));
        return facts;
    }

    private static List<string> ReReviewFacts(ReReview? rr) => rr is null
        ? []
        : [rr.PreviousSha ?? "", string.Join(",", rr.Resolved), string.Join(",", rr.StillOpen), string.Join(",", rr.New)];

    private static List<string> Facts<T>(IEnumerable<T>? items, Func<T, string> select) => (items ?? []).Select(select).ToList();

    // Paths and identifiers must match; the words around them are translated ("— (none)" vs "— (không có)").
    internal static string Code(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var spans = CodeSpanRegex().Matches(text).Select(m => m.Groups["code"].Value).ToList();
        if (spans.Count > 0) return string.Join("|", spans);
        var trimmed = text.Trim();
        return trimmed.Any(char.IsWhiteSpace) || ReportValidator.IsBlank(trimmed) ? "" : trimmed;
    }

    // Keeps the sign and the decimal point but drops thousands separators, so "1,980" = "1.980" and "+2.7 pt" = "+2,7 điểm",
    // while "+76%" ≠ "-76%" and "1.2 s" ≠ "12 ms".
    internal static string Numbers(string? text) => text is null
        ? ""
        : string.Join(",", NumberRegex().Matches(text.Replace('−', '-'))
            .Select(m => m.Groups["sign"].Value + Normalize(m.Groups["digits"].Value)));

    // A separator followed by exactly three digits is a thousands separator; any other is the decimal point.
    private static string Normalize(string number)
    {
        var groups = number.TrimEnd('.', ',').Split('.', ',');
        var result = groups[0];
        for (var i = 1; i < groups.Length; i++)
            result += groups[i].Length == 3 ? groups[i] : "." + groups[i];
        return result;
    }

    private static void Same<T>(IssueList issues, string path, T first, T second)
    {
        if (!EqualityComparer<T>.Default.Equals(first, second))
            issues.Error(path, $"differs between the two reports: '{first}' vs '{second}'");
    }

    private static void SameList(IssueList issues, string path, IReadOnlyList<string> first, IReadOnlyList<string> second)
    {
        if (first.Count != second.Count)
        {
            issues.Error(path, $"has {first.Count} entries in one report and {second.Count} in the other");
            return;
        }
        for (var i = 0; i < first.Count; i++)
            if (first[i] != second[i])
                issues.Error($"{path}[{i}]", $"differs: '{first[i]}' vs '{second[i]}'");
    }

    // A sign counts only when it is not part of a range such as "40-52".
    [GeneratedRegex(@"(?<sign>(?<![\w)])[+-])?(?<digits>\d[\d.,]*)")]
    private static partial Regex NumberRegex();

    [GeneratedRegex(@"`(?<code>[^`]+)`")]
    private static partial Regex CodeSpanRegex();
}
