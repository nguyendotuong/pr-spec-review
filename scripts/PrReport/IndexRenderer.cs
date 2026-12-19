namespace PrReport;

// Summary page for batch mode: one row per PR, highest risk first, linking to each report.
public static class IndexRenderer
{
    private static readonly Dictionary<string, int> RiskOrder = new() { ["high"] = 0, ["medium"] = 1, ["low"] = 2 };
    private static readonly Dictionary<string, string> RiskCss = new() { ["high"] = "bad", ["medium"] = "warn", ["low"] = "ok" };
    private static readonly Dictionary<string, string> VerdictCss = new() { ["ready"] = "ok", ["changes"] = "warn", ["blocked"] = "bad" };

    public static string Render(IReadOnlyList<(string HtmlPath, Report Report)> reports, string outputPath, string lang, DateTime now)
    {
        var s = new Strings(lang);
        var html = new Html(s, new LinkBuilder(null, null, null));
        var outputDir = Path.GetDirectoryName(Path.GetFullPath(outputPath))!;

        var rows = reports
            .OrderBy(x => RiskOrder.GetValueOrDefault(x.Report.Risk ?? "", 3))
            .Select(x =>
            {
                var r = x.Report;
                var href = Path.GetRelativePath(outputDir, Path.GetFullPath(x.HtmlPath)).Replace('\\', '/');
                var done = r.Traceability.Count(t => t.Status == "done");
                var blockers = r.Findings.Count(f => f.Severity == "blocker");
                var tests = r.TestQuality is null ? "—" : $"{ReportValidator.ProvenCount(r)}/{r.Traceability.Count}";
                return (IEnumerable<string>)[
                    $"<a href=\"{Html.Esc(href)}\">#{r.Pr.Number}</a>", html.Inline(r.Pr.Title), Html.Esc(string.Join(", ", r.Stack)),
                    Html.Esc(r.Ticket?.Key ?? "—"), html.Badge(r.Risk, "risk", RiskCss), html.Badge(r.Verdict, "verdict", VerdictCss),
                    $"{done}/{r.Traceability.Count}", blockers.ToString(), Html.Esc(tests),
                ];
            })
            .ToList();

        var body = $"<header class=\"card\"><h1>{Html.Esc(s["idx.title"])}</h1>"
                   + $"<div class=\"meta\">{reports.Count} PR · {now:yyyy-MM-dd HH:mm} · {Html.Esc(s["idx.sorted"])}</div></header>"
                   + html.Section("all", "idx.list", html.Table(
                       ["col.pr", "col.title", "col.stack", "col.ticket", "col.risk", "col.verdict", "col.ac", "col.blockers", "col.tests"], rows));
        return Page.Build(lang, s["idx.title"], body, mermaid: null, withAnalogy: false, withCopy: false);
    }
}
