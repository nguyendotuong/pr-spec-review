using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PrReport;

// Enforces the rules SKILL.md states, so a report that skips a step cannot be rendered.
public static partial class ReportValidator
{
    private const int MinOwnConfidence = 80;

    private static readonly Dictionary<string, double> DefaultNoisePct = new()
    {
        ["api"] = 10, ["db"] = 10, ["web"] = 10, ["bundle"] = 1,
    };

    private static readonly Dictionary<string, string[]> RequiredKindsByRisk = new()
    {
        ["high"] = ["breaking", "hidden_bugs", "security", "tests"],
        ["medium"] = ["hidden_bugs", "tests"],
        ["low"] = [],
    };

    public static IReadOnlyList<ValidationIssue> Validate(Report report, IReadOnlyCollection<string>? ticketItems = null, Report? previous = null)
    {
        var issues = new IssueList();
        CheckGeneratedAt(report, issues);
        CheckVocabulary(report, issues);
        CheckSpecCoverage(report, ticketItems ?? [], issues);
        CheckTraceability(report, issues);
        CheckTestQuality(report, issues);
        CheckRequiredSections(report, issues);
        CheckFindings(report, issues);
        CheckVerdict(report, issues);
        CheckBenchmarks(report, issues);
        CheckReReview(report, previous, issues);
        return issues;
    }

    // Only the criteria sections count when the ticket has them: comments and out-of-scope notes mention ids of other tickets.
    public static IReadOnlyList<string> ExtractTicketItems(string ticketText)
    {
        var lines = ticketText.Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        var hasCriteria = lines.Any(l => HeadingRegex().Match(l) is { Success: true } m && CriteriaHeadingRegex().IsMatch(m.Groups["text"].Value));
        var scope = hasCriteria ? CriteriaSections(lines) : ticketText;
        return TicketItemRegex().Matches(scope).Select(m => m.Value).Distinct().ToList();
    }

    private static string CriteriaSections(string[] lines)
    {
        var sb = new StringBuilder();
        int? openLevel = null;
        foreach (var line in lines)
        {
            var heading = HeadingRegex().Match(line);
            if (!heading.Success)
            {
                if (openLevel is not null) sb.AppendLine(line);
                continue;
            }

            var level = heading.Groups["hashes"].Length;
            if (openLevel is { } open && level > open)
            {
                sb.AppendLine(line);
                continue;
            }
            openLevel = CriteriaHeadingRegex().IsMatch(heading.Groups["text"].Value) ? level : null;
        }
        return sb.ToString();
    }

    // Step 2 picks the latest earlier review by this value, so it must be present and readable.
    private static void CheckGeneratedAt(Report r, IssueList issues)
    {
        if (IsBlank(r.GeneratedAt))
            issues.Error("generated_at", "required (yyyy-MM-dd HH:mm): a re-review finds the latest earlier report by it");
        else if (!DateTime.TryParse(r.GeneratedAt, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            issues.Error("generated_at", $"'{r.GeneratedAt}' is not a date and time (yyyy-MM-dd HH:mm)");
    }

    private static void CheckVocabulary(Report r, IssueList issues)
    {
        if (r.Pr.Number <= 0) issues.Error("pr.number", "must be a positive PR number");
        issues.RequireOneOf("verdict", r.Verdict, Vocabulary.Verdicts);
        issues.RequireOneOf("risk", r.Risk, Vocabulary.Risks);
        issues.OptionalOneOf("pr.host", r.Pr.Host, Vocabulary.Hosts);

        for (var i = 0; i < r.Traceability.Count; i++)
            issues.RequireOneOf($"traceability[{i}].status", r.Traceability[i].Status, Vocabulary.TraceStatuses);

        for (var i = 0; i < r.Checklists.Count; i++)
        {
            issues.RequireOneOf($"checklists[{i}].kind", r.Checklists[i].Kind, Vocabulary.ChecklistKinds);
            for (var j = 0; j < r.Checklists[i].Items.Count; j++)
                issues.RequireOneOf($"checklists[{i}].items[{j}].status", r.Checklists[i].Items[j].Status, Vocabulary.CheckStatuses);
        }

        for (var i = 0; i < r.Patterns.Count; i++)
            issues.RequireOneOf($"patterns[{i}].assessment", r.Patterns[i].Assessment, Vocabulary.Assessments);
        for (var i = 0; i < r.PatternSuggestions.Count; i++)
            issues.RequireOneOf($"pattern_suggestions[{i}].timing", r.PatternSuggestions[i].Timing, Vocabulary.Timings);
        for (var i = 0; i < r.Findings.Count; i++)
        {
            issues.RequireOneOf($"findings[{i}].severity", r.Findings[i].Severity, Vocabulary.Severities);
            issues.OptionalOneOf($"findings[{i}].source", r.Findings[i].Source, Vocabulary.FindingSources);
        }

        if (r.Flow is { } flow)
        {
            for (var i = 0; i < flow.Components.Count; i++)
                issues.RequireOneOf($"flow.components[{i}].change", flow.Components[i].Change, Vocabulary.ComponentChanges);
            CheckAnalogy(flow.Analogy, issues);
            CheckDiagram("flow.sequence", flow.Sequence, "sequenceDiagram", issues);
            CheckDiagram("flow.class_diagram", flow.ClassDiagram, "classDiagram", issues);
        }

        if (r.Security is { } security)
            for (var i = 0; i < security.Endpoints.Count; i++)
                issues.RequireOneOf($"security.endpoints[{i}].status", security.Endpoints[i].Status, Vocabulary.CheckStatuses);

        if (r.TestQuality is { } tq)
        {
            issues.OptionalOneOf("test_quality.ci.status", tq.Ci?.Status, Vocabulary.CiStatuses);
            issues.OptionalOneOf("test_quality.sonar.gate", tq.Sonar?.Gate, Vocabulary.SonarGates);
            for (var i = 0; i < tq.Tests.Count; i++)
            {
                issues.RequireOneOf($"test_quality.tests[{i}].verdict", tq.Tests[i].Verdict, Vocabulary.TestVerdicts);
                for (var j = 0; j < tq.Tests[i].Smells.Count; j++)
                    issues.RequireOneOf($"test_quality.tests[{i}].smells[{j}]", tq.Tests[i].Smells[j], Vocabulary.TestSmells);
            }
            for (var i = 0; i < tq.Bypasses.Count; i++)
                issues.RequireOneOf($"test_quality.bypasses[{i}].kind", tq.Bypasses[i].Kind, Vocabulary.BypassKinds);
            for (var i = 0; i < tq.MutationChecks.Count; i++)
                issues.RequireOneOf($"test_quality.mutation_checks[{i}].result", tq.MutationChecks[i].Result, Vocabulary.MutationResults);
        }

        var benchmarks = r.Performance?.Benchmarks ?? [];
        for (var i = 0; i < benchmarks.Count; i++)
        {
            issues.RequireOneOf($"performance.benchmarks[{i}].level", benchmarks[i].Level, Vocabulary.BenchmarkLevels);
            for (var j = 0; j < benchmarks[i].Metrics.Count; j++)
                issues.OptionalOneOf($"performance.benchmarks[{i}].metrics[{j}].verdict", benchmarks[i].Metrics[j].Verdict, Vocabulary.MetricVerdicts);
        }
    }

    private static void CheckAnalogy(Analogy? analogy, IssueList issues)
    {
        if (analogy is null) return;
        foreach (var (side, building) in new[] { ("before", analogy.Before), ("after", analogy.After) })
        {
            var floors = building?.Floors ?? [];
            var path = $"flow.analogy.{side}";
            if (floors.Count > AnalogyRenderer.MaxFloors)
                issues.Error(path, $"{floors.Count} floors; the drawing holds at most {AnalogyRenderer.MaxFloors}");
            for (var f = 0; f < floors.Count; f++)
            {
                var floor = floors[f];
                if (floor.Gates.Count > AnalogyRenderer.MaxGatesPerFloor)
                    issues.Error($"{path}.floors[{f}]", $"{floor.Gates.Count} gates; at most {AnalogyRenderer.MaxGatesPerFloor} fit on a floor");
                if (floor.Rooms.Count > AnalogyRenderer.MaxRoomsPerFloor)
                    issues.Error($"{path}.floors[{f}]", $"{floor.Rooms.Count} rooms; at most {AnalogyRenderer.MaxRoomsPerFloor} fit on a floor");
                var labels = floor.Gates.Select(g => g.Label).Prepend(floor.Label).Concat(floor.Rooms);
                foreach (var label in labels.Where(l => l?.Length > AnalogyRenderer.MaxLabelLength))
                    issues.Warn($"{path}.floors[{f}]", $"label '{label}' is longer than {AnalogyRenderer.MaxLabelLength} characters and will overlap");
                for (var g = 0; g < floor.Gates.Count; g++)
                    issues.RequireOneOf($"{path}.floors[{f}].gates[{g}].state", floor.Gates[g].State, Vocabulary.GateStates);
            }
        }
        for (var i = 0; i < analogy.Mapping.Count; i++)
            issues.RequireOneOf($"flow.analogy.mapping[{i}].state", analogy.Mapping[i].State, Vocabulary.GateStates);
    }

    // Mermaid fails silently in the browser; these are the mistakes that break a diagram most often.
    private static void CheckDiagram(string path, string? source, string header, IssueList issues)
    {
        if (string.IsNullOrWhiteSpace(source)) return;
        var lines = source.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("%%")).ToList();
        if (lines.Count == 0 || lines[0] != header)
            issues.Error(path, $"must start with '{header}'");

        for (var i = 1; i < lines.Count; i++)
        {
            if (header == "classDiagram" && GenericRegex().IsMatch(lines[i]))
                issues.Error(path, $"line {i + 1}: write generics as Name~T~, not Name<T>: '{lines[i]}'");
            if (header == "sequenceDiagram" && ParticipantRegex().Match(lines[i]) is { Success: true } p && !PlainIdRegex().IsMatch(p.Groups["id"].Value))
                issues.Error(path, $"line {i + 1}: participant id '{p.Groups["id"].Value}' must be a plain ASCII identifier; put the display name after 'as'");
        }
    }

    private static void CheckSpecCoverage(Report r, IReadOnlyCollection<string> ticketItems, IssueList issues)
    {
        var traced = r.Traceability.Select(t => t.Id).OfType<string>().ToHashSet();

        if (r.Verdict != "blocked" && r.SpecItems.Count == 0)
            issues.Error("spec_items", "list every AC/BR/D id from the ticket and docs, so a skipped item can be detected");

        foreach (var id in r.SpecItems.Where(id => !traced.Contains(id)))
            issues.Error("spec_items", $"{id} has no traceability row");

        foreach (var id in ticketItems.Where(id => !traced.Contains(id)))
            issues.Error("traceability", $"{id} appears in the ticket file but has no traceability row");

        foreach (var id in traced.Where(id => r.SpecItems.Count > 0 && !r.SpecItems.Contains(id)))
            issues.Warn("traceability", $"{id} is not listed in spec_items");
    }

    private static void CheckTraceability(Report r, IssueList issues)
    {
        foreach (var duplicate in r.Traceability.GroupBy(t => t.Id).Where(g => g.Count() > 1))
            issues.Error("traceability", $"{duplicate.Key} appears {duplicate.Count()} times");

        // Low-risk PRs (docs, styling, configuration, mapping) often have criteria no unit test can express.
        var needsProof = r.Risk != "low";
        var proven = ProvenItems(r);
        for (var i = 0; i < r.Traceability.Count; i++)
        {
            var item = r.Traceability[i];
            var path = $"traceability[{i}]";
            if (item.Status != "done") continue;
            if (IsBlank(item.Code)) issues.Error(path, $"{item.Id} is done but cites no code");
            if (!needsProof)
            {
                if (IsBlank(item.Test) && IsBlank(item.Note))
                    issues.Warn(path, $"{item.Id} is done without a test: say in note how it was verified");
                continue;
            }
            if (IsBlank(item.Test)) issues.Error(path, $"{item.Id} is done but cites no test; use partial");
            if (!proven.Contains(item.Id ?? ""))
                issues.Error(path, $"{item.Id} is done but no reviewed test with verdict proves covers it; review the test in test_quality.tests or use partial");
        }

        var doneIds = r.Traceability.Where(t => t.Status == "done").Select(t => t.Id).ToHashSet();
        foreach (var check in r.TestQuality?.MutationChecks ?? [])
            if (check.Result == "survived" && doneIds.Contains(check.Item))
                issues.Error("test_quality.mutation_checks", $"{check.Item} is done but its test survived the mutation check; use partial");
    }

    // Tests can be written to pass coverage gates without checking anything; these rules keep the verdicts honest.
    private static void CheckTestQuality(Report r, IssueList issues)
    {
        if (r.TestQuality is not { } tq) return;

        for (var i = 0; i < tq.Tests.Count; i++)
        {
            var test = tq.Tests[i];
            var path = $"test_quality.tests[{i}]";
            var disqualifying = test.Smells.Intersect(Vocabulary.DisqualifyingSmells).ToList();

            if (test.Verdict == "proves" && disqualifying.Count > 0)
                issues.Error(path, $"{test.Name} is marked proves but has {string.Join(", ", disqualifying)}");
            if (test.Verdict is "weak" or "useless" && test.Smells.Count == 0)
                issues.Error(path, $"{test.Name} is {test.Verdict}: list the smells that make it so");
            if (test.Verdict == "useless" && test.Items.Count > 0)
                RequireSeriousFinding(r, test.Finding, path, $"{test.Name} claims to prove {string.Join(", ", test.Items)} but proves nothing", issues);
            else if (test.Verdict == "useless" && IsBlank(test.Finding))
                issues.Warn(path, $"{test.Name} only adds coverage; link a finding so the author sees it");
        }

        for (var i = 0; i < tq.Bypasses.Count; i++)
        {
            var bypass = tq.Bypasses[i];
            var path = $"test_quality.bypasses[{i}]";
            if (bypass.Justified && IsBlank(bypass.Note))
                issues.Error(path, "a justified bypass needs the reason in note");
            if (!bypass.Justified)
                RequireSeriousFinding(r, bypass.Finding, path, $"unjustified {bypass.Kind} at {bypass.Location}", issues);
        }

        if (tq.Diff is { } diff)
        {
            var reviewed = tq.Tests.Count + tq.Bypasses.Count(b => b.Kind == "skipped_test");
            var changed = diff.Added + diff.Modified;
            if (reviewed < changed)
                issues.Warn("test_quality.tests", $"{reviewed} test(s) reviewed, but the diff adds or modifies {changed} test methods; review every one");
        }

        for (var i = 0; i < tq.MutationChecks.Count; i++)
            if (tq.MutationChecks[i].Result == "not_run" && IsBlank(tq.MutationChecks[i].Note))
                issues.Warn($"test_quality.mutation_checks[{i}]", "say why the mutation check was not run");

        if (r.Risk == "high" && r.Traceability.Any(t => t.Status == "done") && tq.MutationChecks.Count == 0)
            issues.Error("test_quality.mutation_checks", "risk high: run the mutation check for up to 3 done items (Step 6)");
    }

    private static void RequireSeriousFinding(Report r, string? findingId, string path, string what, IssueList issues)
    {
        var finding = r.Findings.FirstOrDefault(f => f.Id == findingId);
        if (finding is null)
            issues.Error(path, $"{what}: link a blocker or major finding (finding: F-n)");
        else if (finding.Severity is not ("blocker" or "major"))
            issues.Error(path, $"{what}: finding {findingId} must be blocker or major, not {finding.Severity}");
    }

    private static HashSet<string> ProvenItems(Report r) =>
        (r.TestQuality?.Tests ?? []).Where(t => t.Verdict == "proves").SelectMany(t => t.Items).ToHashSet();

    internal static int ProvenCount(Report r)
    {
        var proven = ProvenItems(r);
        return r.Traceability.Count(t => proven.Contains(t.Id ?? ""));
    }

    private static void CheckRequiredSections(Report r, IssueList issues)
    {
        if (r.Risk is null || !RequiredKindsByRisk.TryGetValue(r.Risk, out var requiredKinds)) return;

        foreach (var kind in requiredKinds)
            if (!r.Checklists.Any(c => c.Kind == kind && c.Items.Count > 0))
                issues.Error("checklists", $"risk {r.Risk} needs a non-empty '{kind}' checklist");

        if (r.Risk is "high" or "medium")
        {
            if (r.TestQuality is null)
                issues.Error("test_quality", $"risk {r.Risk} needs the unit test quality review (Step 6)");
            else
            {
                if (r.TestQuality.Ci is null) issues.Error("test_quality.ci", "read the CI status from the PR (none if there is no CI)");
                if (r.TestQuality.Sonar is null) issues.Error("test_quality.sonar", "read the Sonar quality gate from the PR (none if the repo has no Sonar)");
            }
        }

        if (r.Risk != "high") return;

        if (IsBlank(r.Deploy?.Rollback))
            issues.Error("deploy.rollback", "risk high needs a rollback plan");
        if (r.HumanMustCheck.Count < 2)
            issues.Error("human_must_check", "risk high needs 2-4 places the reviewer must read");
        else if (r.HumanMustCheck.Count > 4)
            issues.Warn("human_must_check", "more than 4 items; keep the ones that matter most");
    }

    private static void CheckFindings(Report r, IssueList issues)
    {
        for (var i = 0; i < r.Findings.Count; i++)
        {
            var finding = r.Findings[i];
            if (IsBlank(finding.Id)) issues.Error($"findings[{i}].id", "needs a stable id such as F-1");

            var isOwn = IsBlank(finding.Source) || finding.Source == Vocabulary.OwnSource;
            if (isOwn && finding.Confidence is < MinOwnConfidence)
                issues.Error($"findings[{i}]", $"confidence {finding.Confidence} is below {MinOwnConfidence}; move it to human_must_check");

            if (finding.Severity is "blocker" or "major" && IsBlank(finding.Comment))
                issues.Warn($"findings[{i}].comment", "add a ready-to-paste PR comment");
        }

        foreach (var duplicate in r.Findings.Where(f => !IsBlank(f.Id)).GroupBy(f => f.Id).Where(g => g.Count() > 1))
            issues.Error("findings", $"{duplicate.Key} appears {duplicate.Count()} times");
    }

    private static void CheckVerdict(Report r, IssueList issues)
    {
        if (IsBlank(r.Ticket?.Key) && r.Verdict != "blocked")
            issues.Error("verdict", "no ticket key: the verdict must be blocked");

        var reasons = NotReadyReasons(r);
        if (r.Verdict == "ready" && reasons.Count > 0)
            issues.Error("verdict", $"cannot be ready: {string.Join("; ", reasons)}");
        if (r.Verdict == "changes" && reasons.Count == 0 && r.Traceability.All(t => t.Status != "partial"))
            issues.Warn("verdict", "changes, but no blocker/major finding, failed gate or AC gap explains it");

        if (r.Verdict == "ready" && IsBlank(r.ApprovalNote))
            issues.Error("approval_note", "a ready verdict needs the draft approval note");
        if (r.Verdict != "ready" && !IsBlank(r.ApprovalNote))
            issues.Error("approval_note", "write the approval note only when the verdict is ready");
    }

    private static List<string> NotReadyReasons(Report r)
    {
        var reasons = new List<string>();
        var serious = r.Findings.Count(f => f.Severity is "blocker" or "major");
        if (serious > 0) reasons.Add($"{serious} blocker/major finding(s)");

        var gaps = r.Traceability.Where(t => t.Status is "missing" or "contradicts").Select(t => t.Id).ToList();
        if (gaps.Count > 0) reasons.Add($"AC/BR missing or contradicting: {string.Join(", ", gaps)}");

        if (r.TestQuality?.Ci?.Status == "failed") reasons.Add("CI failed");
        if (r.TestQuality?.Sonar?.Gate == "failed") reasons.Add("Sonar quality gate failed");
        return reasons;
    }

    private static void CheckBenchmarks(Report r, IssueList issues)
    {
        var benchmarks = r.Performance?.Benchmarks ?? [];
        for (var i = 0; i < benchmarks.Count; i++)
        {
            var bench = benchmarks[i];
            var path = $"performance.benchmarks[{i}]";
            if (bench.Measured && bench.Evidence.Count == 0)
                issues.Error(path, "measured numbers need the raw output files in evidence");
            if (bench.Measured && bench.Runs is null)
                issues.Warn(path, "state how many runs the numbers come from (runs)");
            if (bench.Runs is < 1)
                issues.Error(path, "runs must be at least 1");

            for (var j = 0; j < bench.Metrics.Count; j++)
                CheckMetric(bench, bench.Metrics[j], $"{path}.metrics[{j}]", issues);
        }
    }

    private static void CheckMetric(Benchmark bench, Metric metric, string path, IssueList issues)
    {
        if (IsBlank(metric.Verdict)) return;

        if (IsBlank(metric.Base))
        {
            issues.Error(path, $"{metric.Name} has no base value, so it cannot be better, same or worse; leave verdict empty");
            return;
        }

        var noise = metric.NoisePct ?? bench.NoisePct ?? DefaultNoisePct.GetValueOrDefault(bench.Level ?? "", double.NaN);
        if (double.IsNaN(noise) || ParsePercent(metric.Delta) is not { } delta) return;

        var beyondNoise = Math.Abs(delta) > noise;
        if (beyondNoise && metric.Verdict == "same")
            issues.Error(path, $"{metric.Name} changed {metric.Delta}, beyond the ±{noise}% noise threshold, but is marked same");
        if (!beyondNoise && metric.Verdict != "same")
            issues.Error(path, $"{metric.Name} changed {metric.Delta}, inside the ±{noise}% noise threshold, but is marked {metric.Verdict}");
    }

    private static void CheckReReview(Report r, Report? previous, IssueList issues)
    {
        if (r.ReReview is not { } rr) return;
        if (previous is null)
            issues.Warn("re_review", "the previous report (<previous_sha7>.<lang>.json) is not next to this one: resolved findings show without their description and ids cannot be checked");
        else
            CheckAgainstPrevious(rr, previous, issues);

        if (IsBlank(rr.PreviousSha)) issues.Error("re_review.previous_sha", "required for a re-review");

        var current = r.Findings.Select(f => f.Id).OfType<string>().ToHashSet();
        foreach (var id in rr.Resolved.Where(current.Contains))
            issues.Error("re_review.resolved", $"{id} is listed as resolved but is still in findings");
        foreach (var id in rr.StillOpen.Concat(rr.New).Where(id => !current.Contains(id)))
            issues.Error("re_review", $"{id} is listed as still open or new but is not in findings");
        foreach (var id in current.Where(id => !rr.StillOpen.Contains(id) && !rr.New.Contains(id)))
            issues.Error("re_review", $"{id} must be listed in still_open or new");
    }

    // Finding ids are stable across reviews; the previous report is the only way to hold the reviewer to that.
    private static void CheckAgainstPrevious(ReReview rr, Report previous, IssueList issues)
    {
        if (rr.PreviousSha is { } sha && previous.Pr.HeadSha is { } previousHead
            && !previousHead.StartsWith(sha, StringComparison.OrdinalIgnoreCase) && !sha.StartsWith(previousHead, StringComparison.OrdinalIgnoreCase))
            issues.Error("re_review.previous_sha", $"{sha} does not match the previous report's head {previousHead}");

        var before = previous.Findings.Select(f => f.Id).OfType<string>().ToHashSet();
        // Ids resolved in the previous review are gone from its findings but still taken.
        var used = before.Concat(previous.ReReview?.Resolved ?? []).ToHashSet();
        foreach (var id in rr.Resolved.Concat(rr.StillOpen).Where(id => !before.Contains(id)))
            issues.Error("re_review", $"{id} is listed as resolved or still open but was not a finding in the previous review");
        foreach (var id in rr.New.Where(used.Contains))
            issues.Error("re_review.new", $"{id} was already used in the previous review: a problem still present keeps its id, a new one takes the next unused number");
        foreach (var id in before.Where(id => !rr.Resolved.Contains(id) && !rr.StillOpen.Contains(id)))
            issues.Error("re_review", $"{id} from the previous review is neither resolved nor still open");
    }

    internal static double? ParsePercent(string? text)
    {
        if (text is null) return null;
        var match = PercentRegex().Match(text.Replace('−', '-'));
        if (!match.Success) return null;
        var value = double.Parse(match.Groups["value"].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
        return match.Groups["sign"].Value == "-" ? -value : value;
    }

    internal static bool IsBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) || value.Trim() is "—" or "-" or "–" or "n/a";

    [GeneratedRegex(@"\b(?:AC|BR)-\d+\b")]
    private static partial Regex TicketItemRegex();

    [GeneratedRegex(@"^(?<hashes>#{1,6})\s+(?<text>.+)$")]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"acceptance|criteria|business rule|tiêu chí|quy tắc", RegexOptions.IgnoreCase)]
    private static partial Regex CriteriaHeadingRegex();

    [GeneratedRegex(@"\w<\w")]
    private static partial Regex GenericRegex();

    [GeneratedRegex(@"^(?:participant|actor)\s+(?<id>\S+)")]
    private static partial Regex ParticipantRegex();

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex PlainIdRegex();

    [GeneratedRegex(@"^\s*(?<sign>[+-])?\s*(?<value>\d+(?:[.,]\d+)?)\s*%\s*$")]
    private static partial Regex PercentRegex();
}
