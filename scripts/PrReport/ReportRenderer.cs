using System.Text;

namespace PrReport;

public sealed class ReportRenderer
{
    private static readonly Dictionary<string, string> VerdictCss = new() { ["ready"] = "ok", ["changes"] = "warn", ["blocked"] = "bad" };
    private static readonly Dictionary<string, string> RiskCss = new() { ["high"] = "bad", ["medium"] = "warn", ["low"] = "ok" };
    private static readonly Dictionary<string, string> TraceCss = new()
        { ["done"] = "ok", ["partial"] = "warn", ["missing"] = "bad", ["contradicts"] = "bad", ["later"] = "na" };
    private static readonly Dictionary<string, string> CheckCss = new() { ["pass"] = "ok", ["warn"] = "warn", ["fail"] = "bad", ["na"] = "na" };
    private static readonly Dictionary<string, string> AssessCss = new() { ["ok"] = "ok", ["warn"] = "warn", ["bad"] = "bad" };
    private static readonly Dictionary<string, string> ChangeCss = new() { ["new"] = "ok", ["modified"] = "warn", ["removed"] = "bad" };
    private static readonly Dictionary<string, string> TimingCss = new() { ["now"] = "warn", ["later"] = "na" };
    private static readonly Dictionary<string, string> SeverityCss = new() { ["blocker"] = "bad", ["major"] = "warn", ["minor"] = "na" };
    private static readonly Dictionary<string, string> SonarCss = new() { ["passed"] = "ok", ["failed"] = "bad", ["none"] = "na" };
    private static readonly Dictionary<string, string> TestVerdictCss = new() { ["proves"] = "ok", ["weak"] = "warn", ["useless"] = "bad" };
    private static readonly Dictionary<string, string> JustifiedCss = new() { ["yes"] = "ok", ["no"] = "bad" };
    private static readonly Dictionary<string, string> CiCss = new() { ["passed"] = "ok", ["failed"] = "bad", ["pending"] = "warn", ["none"] = "na" };
    private static readonly Dictionary<string, string> MutationCss = new() { ["killed"] = "ok", ["survived"] = "bad", ["not_run"] = "na" };
    private static readonly Dictionary<string, string> MetricCss = new() { ["better"] = "ok", ["same"] = "na", ["worse"] = "bad" };
    private static readonly Dictionary<string, int> SeverityOrder = new() { ["blocker"] = 0, ["major"] = 1, ["minor"] = 2 };
    private static readonly Dictionary<string, int> TestVerdictOrder = new() { ["useless"] = 0, ["weak"] = 1, ["proves"] = 2 };

    // Kinds shown inside their own section; every other kind goes to the Checklist section.
    private static readonly HashSet<string> KindsWithOwnSection = ["solid", "security", "deploy", "performance"];

    private readonly Report _r;
    private readonly Report? _previous;
    private readonly Strings _s;
    private readonly Html _html;
    private readonly LinkBuilder _links;

    private ReportRenderer(Report report, Report? previous, Strings strings)
    {
        _r = report;
        _previous = previous;
        _s = strings;
        _links = LinkBuilder.For(report.Pr);
        _html = new Html(strings, _links);
    }

    public static string Render(Report report, string lang, MermaidSource mermaid, DateTime now, Report? previous = null)
    {
        var renderer = new ReportRenderer(report, previous, new Strings(lang));
        var flow = report.Flow;
        var hasDiagrams = !string.IsNullOrWhiteSpace(flow?.Sequence) || !string.IsNullOrWhiteSpace(flow?.ClassDiagram);
        return Page.Build(lang, renderer.Title(), renderer.Body(now), hasDiagrams ? mermaid : null,
            withAnalogy: flow?.Analogy is not null,
            withCopy: report.Findings.Any(f => !string.IsNullOrWhiteSpace(f.Comment)));
    }

    private string Title() => $"PR #{_r.Pr.Number} — {_r.Pr.Title}";

    private string Body(DateTime now)
    {
        var generated = _r.GeneratedAt ?? now.ToString("yyyy-MM-dd HH:mm");
        return string.Concat(
            Header(),
            ReReviewSection(),
            _html.Section("spec", "sec.spec", SpecBody()),
            _html.Section("trace", "sec.trace", TraceBody()),
            _html.Section("tests", "sec.tests", TestQualityBody()),
            _html.Section("flow", "sec.flow", FlowBody()),
            _html.Section("patterns", "sec.patterns", PatternsBody()),
            _html.Section("security", "sec.security", SecurityBody()),
            _html.Section("deploy", "sec.deploy", DeployBody()),
            _html.Section("perf", "sec.perf", PerformanceBody()),
            _html.Section("checklists", "sec.checklists", ChecklistsBody()),
            _html.Section("findings", "sec.findings", FindingsBody()),
            _html.Section("conclusion", "sec.conclusion", ConclusionBody()),
            $"<p class=\"meta\">{E(_s["footer.generated"])} {E(generated)} {E(_s["footer.by"])}</p>");
    }

    private string Header()
    {
        var pr = _r.Pr;
        var title = Title();
        var prLink = pr.Url is null ? E(title) : $"<a href=\"{E(pr.Url)}\">{E(title)}</a>";
        var ticket = _r.Ticket?.Key ?? _s["label.no_ticket"];
        var ticketHtml = _r.Ticket?.Url is null ? E(ticket) : $"<a href=\"{E(_r.Ticket.Url)}\">{E(ticket)}</a>";
        var sha = (pr.HeadSha ?? "").Length > 10 ? pr.HeadSha![..10] : pr.HeadSha ?? "";
        var commit = _links.Commit() is { } commitUrl ? $"<a href=\"{E(commitUrl)}\"><code>{E(sha)}</code></a>" : $"<code>{E(sha)}</code>";
        var docs = _r.Docs.Count == 0 ? "n/a" : string.Join(", ", _r.Docs);
        var stack = string.Concat(_r.Stack.Select(st => _html.Badge(st, "na")));

        var trace = _r.Traceability;
        var done = trace.Count(t => t.Status == "done");
        var withIssues = trace.Count(t => t.Status is "partial" or "missing" or "contradicts");
        var blockers = _r.Findings.Count(f => f.Severity == "blocker");
        var majors = _r.Findings.Count(f => f.Severity == "major");
        var proven = ReportValidator.ProvenCount(_r);
        var testStat = _r.TestQuality is null
            ? Stat("—", _s["stat.tests"], "na")
            : Stat($"{proven}/{trace.Count}", _s["stat.tests"], proven == trace.Count && trace.Count > 0 ? "ok" : "warn");

        return $"<header class=\"card\"><h1>{prLink}</h1>"
               + $"<div class=\"meta\">{E(_s["label.ticket"])} {ticketHtml} · {E(_s["label.docs"])} {E(docs)} · {E(pr.Author)}"
               + $" · <code>{E(pr.Head)}</code> → <code>{E(pr.Base)}</code> · commit {commit}"
               + $" · {E(pr.Files?.ToString() ?? "?")} {E(_s["label.files"])}, +{E(pr.Additions?.ToString() ?? "?")}/−{E(pr.Deletions?.ToString() ?? "?")}</div>"
               + $"<div class=\"badges\">{_html.Badge(_r.Verdict, "verdict", VerdictCss)} {_html.Badge(_r.Risk, "risk", RiskCss)} {stack}</div>"
               + $"<p>{I(_r.VerdictReason)}</p>"
               + "<div class=\"summary-grid\">"
               + Stat($"{done}/{trace.Count}", _s["stat.ac_done"], done == trace.Count && trace.Count > 0 ? "ok" : "warn")
               + Stat(withIssues.ToString(), _s["stat.ac_issues"], withIssues > 0 ? "warn" : "ok")
               + Stat(blockers.ToString(), _s["stat.blockers"], blockers > 0 ? "bad" : "ok")
               + Stat(majors.ToString(), _s["stat.majors"], majors > 0 ? "warn" : "ok")
               + testStat
               + "</div></header>"
               + Nav();
    }

    private string Nav()
    {
        var links = new List<(string Anchor, string Key)>();
        if (_r.ReReview is not null) links.Add(("rereview", "nav.rereview"));
        links.AddRange([
            ("spec", "nav.spec"), ("trace", "nav.trace"), ("tests", "nav.tests"), ("flow", "nav.flow"),
            ("patterns", "nav.patterns"), ("security", "nav.security"), ("deploy", "nav.deploy"), ("perf", "nav.perf"),
            ("checklists", "nav.checklists"), ("findings", "nav.findings"), ("conclusion", "nav.conclusion"),
        ]);
        return "<nav class=\"toc\">" + string.Concat(links.Select(l => $"<a href=\"#{l.Anchor}\">{E(_s[l.Key])}</a>")) + "</nav>";
    }

    private string ReReviewSection()
    {
        if (_r.ReReview is not { } rr) return "";
        // Resolved findings are gone from this report; their description comes from the previous one.
        var byId = (_previous?.Findings ?? []).Concat(_r.Findings).Where(f => f.Id is not null)
            .GroupBy(f => f.Id!).ToDictionary(g => g.Key, g => g.Last());
        string Column(string key, IEnumerable<string> ids, string css) =>
            $"<div class=\"{css}\"><h3>{E(_s[key])} · {ids.Count()}</h3>"
            + _html.List(ids.Select(id => byId.TryGetValue(id, out var f) ? $"{id}: {f.Issue}" : id)) + "</div>";

        var previous = rr.PreviousReport is null ? "" : $" · <a href=\"{E(rr.PreviousReport)}\">{E(_s["rr.report"])}</a>";
        var body = $"<p class=\"meta\">{E(_s["rr.previous"])} <code>{E(rr.PreviousSha)}</code>{previous}</p>"
                   + (string.IsNullOrWhiteSpace(rr.Note) ? "" : $"<p>{I(rr.Note)}</p>")
                   + "<div class=\"rr\">"
                   + Column("rr.resolved", rr.Resolved, "")
                   + Column("rr.still_open", rr.StillOpen, "")
                   + Column("rr.new", rr.New, "")
                   + "</div>";
        return _html.Section("rereview", "sec.rereview", body);
    }

    private string SpecBody()
    {
        var spec = _r.SpecSummary ?? new SpecSummary();
        return $"<p>{I(spec.Goal)}</p>"
               + $"<h3>{E(_s["spec.in_scope"])}</h3>{_html.List(spec.Scope)}"
               + $"<h3>{E(_s["spec.out_of_scope"])}</h3>{_html.List(spec.OutOfScope)}"
               + $"<h3>{E(_s["spec.gaps"])}</h3>{_html.List(_r.SpecGaps)}";
    }

    private string TraceBody()
    {
        var rows = _r.Traceability.Select(t => Row(
            $"<b>{E(t.Id)}</b>", I(t.Requirement), _html.Location(t.Code), I(t.Test),
            _html.Badge(t.Status, "trace", TraceCss), I(t.Note))).ToList();
        return _html.Table(["col.id", "col.requirement", "col.code", "col.test", "col.status", "col.note"], rows)
               + $"<h3>{E(_s["trace.out_of_scope"])}</h3>{_html.List(_r.OutOfScopeChanges)}";
    }

    private string TestQualityBody()
    {
        if (_r.TestQuality is not { } tq) return _html.Empty();
        var sb = new StringBuilder();

        sb.Append($"<h3>{E(_s["tq.gates"])}</h3>");
        if (tq.Ci is { } ci)
            sb.Append($"<p>{_html.Badge(ci.Status, "ci", CiCss)} {I(ci.Summary)}{Link(ci.Url)}</p>");
        if (tq.Sonar is { } sonar)
        {
            var coverage = string.IsNullOrWhiteSpace(sonar.NewCoverage) ? "" : $" {E(_s["tq.new_coverage"])} <b>{E(sonar.NewCoverage)}</b>.";
            sb.Append($"<p>{_html.Badge(sonar.Gate, "sonar", SonarCss)}{coverage} {I(sonar.Summary)}{Link(sonar.Url)}</p>");
        }

        if (tq.Diff is { } d)
            sb.Append($"<h3>{E(_s["tq.diff"])}</h3><div class=\"summary-grid\">")
              .Append(Stat(d.Added.ToString(), _s["tq.added"], "na"))
              .Append(Stat(d.Modified.ToString(), _s["tq.modified"], "na"))
              .Append(Stat(d.Deleted.ToString(), _s["tq.deleted"], d.Deleted > 0 ? "warn" : "na"))
              .Append(Stat(d.Skipped.ToString(), _s["tq.skipped"], d.Skipped > 0 ? "warn" : "na"))
              .Append("</div>");

        var testRows = tq.Tests
            .OrderBy(t => TestVerdictOrder.GetValueOrDefault(t.Verdict ?? "", 3))
            .Select(t => Row(
                I(t.Name), E(string.Join(", ", t.Items)), _html.Badge(t.Verdict, "tv", TestVerdictCss),
                Smells(t.Smells), _html.Location(t.Evidence), E(t.Finding), I(t.Note)))
            .ToList();
        sb.Append($"<h3>{E(_s["tq.tests"])}</h3><p class=\"meta\">{E(_s["tq.tests_hint"])}</p>")
          .Append(_html.Table(["col.test", "col.items", "col.verdict_test", "col.smells", "col.evidence", "col.finding", "col.note"], testRows));

        sb.Append($"<h3>{E(_s["tq.bypasses"])}</h3>");
        if (tq.Bypasses.Count == 0)
            sb.Append($"<p class=\"empty\">{E(_s["tq.no_bypass"])}</p>");
        else
            sb.Append(_html.Table(["col.kind", "col.location", "col.change", "col.justified", "col.finding", "col.note"],
                tq.Bypasses.Select(b => Row(
                    _html.Badge(_s[$"bypass.{b.Kind}"], b.Justified ? "na" : "warn"),
                    _html.Location(b.Location), I(b.Change), _html.Badge(b.Justified ? "yes" : "no", "just", JustifiedCss),
                    E(b.Finding), I(b.Note))).ToList()));

        if (tq.MutationChecks.Count > 0)
        {
            var rows = tq.MutationChecks.Select(m => Row(
                $"<b>{E(m.Item)}</b>", I(m.Change), I(m.Test), _html.Badge(m.Result, "mut", MutationCss),
                Evidence(m.Evidence) + (string.IsNullOrWhiteSpace(m.Note) ? "" : $" {I(m.Note)}"))).ToList();
            sb.Append($"<h3>{E(_s["tq.mutation"])}</h3><p class=\"meta\">{E(_s["tq.mutation_hint"])}</p>")
              .Append(_html.Table(["col.item", "col.mutation", "col.test", "col.result", "col.evidence"], rows));
        }

        if (!string.IsNullOrWhiteSpace(tq.Note)) sb.Append($"<div class=\"note\">{I(tq.Note)}</div>");
        return sb.ToString();
    }

    private string Smells(List<string> smells) =>
        string.Join("<br>", smells.Select(smell => E(_s[$"smell.{smell}"])));

    private static string Link(string? url) => url is null ? "" : $" <a href=\"{E(url)}\">{E(url)}</a>";

    private string FlowBody()
    {
        var flow = _r.Flow ?? new Flow();
        var rows = flow.Components.Select(c => Row(
            I(c.Name), E(c.Layer), I(c.Role), _html.Badge(c.Change, "change", ChangeCss))).ToList();
        return new AnalogyRenderer(_s, _html).Render(flow.Analogy)
               + $"<h3>{E(_s["flow.components"])}</h3><p>{I(flow.Description)}</p>"
               + _html.Table(["col.class", "col.layer", "col.role", "col.change"], rows)
               + Mermaid(flow.Sequence, "diagram.sequence")
               + Mermaid(flow.ClassDiagram, "diagram.class");
    }

    private string PatternsBody()
    {
        var patternRows = _r.Patterns.Select(p => Row(
            $"<b>{E(p.Name)}</b>", I(p.Where), _html.Badge(p.Assessment, "assess", AssessCss), I(p.Note))).ToList();
        var suggestionRows = _r.PatternSuggestions.Select(g => Row(
            _html.Location(g.Where), I(g.Problem), $"<b>{E(g.Pattern)}</b>", I(g.Why), _html.Badge(g.Timing, "timing", TimingCss))).ToList();
        return _html.Table(["col.pattern", "col.where", "col.assessment", "col.remarks"], patternRows)
               + ChecklistsOfKind("solid")
               + $"<h3>{E(_s["pat.suggestions"])}</h3>"
               + _html.Table(["col.where", "col.problem", "col.suggestion", "col.tradeoff", "col.when"], suggestionRows);
    }

    private string SecurityBody()
    {
        var security = _r.Security ?? new Security();
        var rows = security.Endpoints.Select(e => Row(
            $"<code>{E(e.Endpoint)}</code>", I(e.Protection), I(e.Scope), _html.Badge(e.Status, "check", CheckCss), _html.Location(e.Evidence))).ToList();
        return (string.IsNullOrWhiteSpace(security.Note) ? "" : $"<p>{I(security.Note)}</p>")
               + $"<h3>{E(_s["security.endpoints"])}</h3>"
               + _html.Table(["col.endpoint", "col.protection", "col.scope", "col.status", "col.evidence"], rows)
               + ChecklistsOfKind("security");
    }

    private string DeployBody()
    {
        var deploy = _r.Deploy ?? new Deploy();
        var steps = deploy.Steps.Count == 0
            ? _html.Empty()
            : "<ol>" + string.Concat(deploy.Steps.Select(st => $"<li>{I(st)}</li>")) + "</ol>";
        return (string.IsNullOrWhiteSpace(deploy.Note) ? "" : $"<p>{I(deploy.Note)}</p>")
               + $"<h3>{E(_s["deploy.steps"])}</h3>{steps}"
               + $"<h3>{E(_s["deploy.rollback"])}</h3>"
               + (string.IsNullOrWhiteSpace(deploy.Rollback) ? _html.Empty() : $"<div class=\"note\">{I(deploy.Rollback)}</div>")
               + ChecklistsOfKind("deploy");
    }

    private string PerformanceBody()
    {
        var perf = _r.Performance ?? new Performance();
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(perf.MethodNote) || !string.IsNullOrWhiteSpace(perf.Environment))
            sb.Append($"<div class=\"note\"><b>{E(_s["perf.how"])}</b> {I(perf.MethodNote)}")
              .Append(string.IsNullOrWhiteSpace(perf.Environment) ? "" : $"<br><b>{E(_s["perf.env"])}</b> {I(perf.Environment)}")
              .Append("</div>");

        if (perf.Benchmarks.Count == 0) sb.Append($"<p class=\"empty\">{E(_s["perf.none"])}</p>");
        foreach (var b in perf.Benchmarks)
        {
            var level = b.Level is null ? "" : _s[$"level.{b.Level}"] + (string.IsNullOrWhiteSpace(b.Tool) ? "" : $" · {b.Tool}");
            var measured = b.Measured ? _html.Badge(_s["perf.measured"], "ok") : _html.Badge(_s["perf.not_measured"], "warn");
            var meta = new List<string>();
            if (!string.IsNullOrWhiteSpace(b.Method)) meta.Add(I(b.Method));
            if (b.Runs is { } runs) meta.Add($"{runs} {E(_s["perf.runs"])}");
            if (b.NoisePct is { } noise) meta.Add($"{E(_s["perf.noise"])}{noise:0.#}%");
            var rows = b.Metrics.Select(m => Row(
                E(m.Name), E(m.Base), E(m.Head), E(m.Delta), _html.Badge(m.Verdict, "metric", MetricCss))).ToList();

            sb.Append($"<h3>{I(b.Scenario)}</h3><div class=\"badges\">{_html.Badge(level, "na")} {measured}</div>")
              .Append(meta.Count == 0 ? "" : $"<p class=\"meta\">{string.Join(" · ", meta)}</p>")
              .Append(_html.Table(["col.metric", "col.base", "col.head", "col.delta", "col.assessment"], rows))
              .Append(string.IsNullOrWhiteSpace(b.Note) ? "" : $"<p>{I(b.Note)}</p>")
              .Append(b.Evidence.Count == 0 ? "" : $"<p class=\"ev meta\">{E(_s["perf.evidence"])} {string.Concat(b.Evidence.Select(EvidenceLink))}</p>");
        }

        sb.Append(ChecklistsOfKind("performance"))
          .Append($"<h3>{E(_s["perf.notes"])}</h3>{_html.List(perf.Notes)}");
        if (perf.Suggested.Count > 0)
            sb.Append($"<h3>{E(_s["perf.suggested"])}</h3>{_html.List(perf.Suggested)}");
        return sb.ToString();
    }

    private string ChecklistsBody()
    {
        var html = string.Concat(_r.Checklists.Where(c => !KindsWithOwnSection.Contains(c.Kind ?? "")).Select(Checklist));
        return html.Length == 0 ? _html.Empty() : html;
    }

    private string ChecklistsOfKind(string kind) => string.Concat(_r.Checklists.Where(c => c.Kind == kind).Select(Checklist));

    private string Checklist(Checklist c)
    {
        var rows = c.Items.Select(i => Row(I(i.Check), _html.Badge(i.Status, "check", CheckCss), _html.Location(i.Evidence))).ToList();
        var title = string.IsNullOrWhiteSpace(c.Title) ? _s[$"kind.{c.Kind ?? "other"}"] : c.Title;
        var pass = c.Items.Count(i => i.Status == "pass");
        var warn = c.Items.Count(i => i.Status == "warn");
        var fail = c.Items.Count(i => i.Status == "fail");
        return $"<h3>{E(title)} <span class=\"meta\">· {pass} {E(_s["cl.pass"])}, {warn} {E(_s["cl.warn"])}, {fail} {E(_s["cl.fail"])}</span></h3>"
               + _html.Table(["col.check", "col.result", "col.evidence"], rows);
    }

    private string FindingsBody()
    {
        var rows = _r.Findings
            .OrderBy(f => SeverityOrder.GetValueOrDefault(f.Severity ?? "", 3))
            .Select(f => Row(
                $"<b>{E(f.Id)}</b>", _html.Badge(f.Severity, "sev", SeverityCss), E(f.Category), _html.Location(f.Location),
                I(f.Issue) + Comment(f.Comment), I(f.Fix), E(f.Confidence?.ToString()), E(f.Source)))
            .ToList();
        return _html.Table(["col.id", "col.severity", "col.category", "col.location", "col.issue", "col.fix", "col.confidence", "col.source"], rows);
    }

    private string Comment(string? comment) => string.IsNullOrWhiteSpace(comment)
        ? ""
        : $"<details><summary>{E(_s["finding.comment"])}</summary><pre class=\"src\">{E(comment)}</pre>"
          + $"<button class=\"copy\" data-done=\"{E(_s["copied"])}\">{E(_s["copy"])}</button></details>";

    private string ConclusionBody() =>
        $"<h3>{E(_s["concl.must_read"])}</h3>{_html.List(_r.HumanMustCheck)}"
        + (string.IsNullOrWhiteSpace(_r.ApprovalNote) ? "" : $"<h3>{E(_s["concl.approval"])}</h3><div class=\"note\">{E(_r.ApprovalNote)}</div>");

    private string Mermaid(string? source, string titleKey) => string.IsNullOrWhiteSpace(source)
        ? ""
        : $"<h3>{E(_s[titleKey])}</h3><pre class=\"mermaid\">{E(source.Trim())}</pre>"
          + $"<details><summary>{E(_s["mermaid.source"])}</summary><pre class=\"src\">{E(source.Trim())}</pre></details>";

    private string Evidence(string? path) => string.IsNullOrWhiteSpace(path) ? "" : $"<span class=\"ev\">{EvidenceLink(path)}</span>";

    private static string EvidenceLink(string path) => $"<a href=\"{E(path)}\">{E(Path.GetFileName(path))}</a>";

    private static string Stat(string value, string label, string css) =>
        $"<div class=\"stat {css}\"><b>{E(value)}</b><span>{E(label)}</span></div>";

    private static IEnumerable<string> Row(params string[] cells) => cells;

    private static string E(string? value) => Html.Esc(value);

    private string I(string? value) => _html.Inline(value);
}
