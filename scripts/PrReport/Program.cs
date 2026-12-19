using System.Text.Json;
using PrReport;

const string Usage = """
Usage:
  check  <report.json> [--pair <other-language.json>] [--ticket <ticket.md>]
  render <report.json> -o <report.html> [--lang vi|en] [--ticket <ticket.md>]
         [--mermaid cdn | --mermaid shared:<mermaid.min.js> | --mermaid inline:<mermaid.min.js>]
  index  <a.json> [<b.json> ...] -o <index.html> [--lang vi|en]

Exit codes: 0 ok, 1 the report breaks a rule (fix the JSON), 2 bad arguments or unreadable file.
""";

try
{
    return Run(args);
}
catch (Exception ex) when (ex is JsonException or IOException or ArgumentException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 2;
}

static int Run(string[] args)
{
    if (args.Length < 2)
    {
        Console.Error.WriteLine(Usage);
        return 2;
    }

    var (inputs, options) = CommandLine.Parse(args[0], args[1..]);
    return args[0] switch
    {
        "check" when inputs.Count == 1 => Check(inputs[0], options),
        "render" when inputs.Count == 1 && options.ContainsKey("-o") => Render(inputs[0], options),
        "index" when inputs.Count >= 1 && options.ContainsKey("-o") => Index(inputs, options),
        _ => UsageError(),
    };
}

static int Check(string input, Dictionary<string, string> options)
{
    var report = ReportJson.Load(input);
    var issues = ReportValidator.Validate(report, TicketItems(options), PreviousReport.Find(input, report)).ToList();
    if (options.TryGetValue("--pair", out var pairPath))
    {
        var pair = ReportJson.Load(pairPath);
        issues.AddRange(ReportValidator.Validate(pair, TicketItems(options), PreviousReport.Find(pairPath, pair))
            .Select(i => i with { Path = $"{Path.GetFileName(pairPath)}: {i.Path}" }));
        issues.AddRange(ParityValidator.Compare(report, pair).Select(i => i with { Path = $"pair: {i.Path}" }));
    }
    return PrintIssues(issues);
}

static int Render(string input, Dictionary<string, string> options)
{
    var report = ReportJson.Load(input);
    var previous = PreviousReport.Find(input, report);
    if (PrintIssues(ReportValidator.Validate(report, TicketItems(options), previous)) != 0)
    {
        Console.Error.WriteLine("HTML not written: fix the errors above and render again.");
        return 1;
    }

    var output = Path.GetFullPath(options["-o"]);
    Directory.CreateDirectory(Path.GetDirectoryName(output)!);
    var lang = options.GetValueOrDefault("--lang") ?? report.Lang ?? "vi";
    var mermaid = ResolveMermaid(options.GetValueOrDefault("--mermaid") ?? "cdn", Path.GetDirectoryName(output)!);
    File.WriteAllText(output, ReportRenderer.Render(report, lang, mermaid, DateTime.Now, previous));
    Console.WriteLine(output);
    return 0;
}

static int Index(List<string> inputs, Dictionary<string, string> options)
{
    var lang = options.GetValueOrDefault("--lang") ?? "vi";
    var reports = inputs.Select(p => (Path.ChangeExtension(p, ".html"), ReportJson.Load(p))).ToList();
    var output = Path.GetFullPath(options["-o"]);
    Directory.CreateDirectory(Path.GetDirectoryName(output)!);
    File.WriteAllText(output, IndexRenderer.Render(reports, output, lang, DateTime.Now));
    Console.WriteLine(output);
    return 0;
}

// "shared" copies mermaid.min.js next to the report once, so every report in the folder stays small and works offline.
static MermaidSource ResolveMermaid(string mode, string outputDir)
{
    if (mode == "cdn") return MermaidSource.Cdn;
    var separator = mode.IndexOf(':');
    if (separator < 0) throw new ArgumentException($"Unknown --mermaid value '{mode}'.");
    var (kind, path) = (mode[..separator], mode[(separator + 1)..]);
    switch (kind)
    {
        case "inline":
            return new MermaidSource(null, File.ReadAllText(path));
        case "shared":
            var target = Path.Combine(outputDir, "mermaid.min.js");
            if (!File.Exists(target) || new FileInfo(target).Length != new FileInfo(path).Length)
                File.Copy(path, target, overwrite: true);
            return new MermaidSource("mermaid.min.js", null);
        default:
            throw new ArgumentException($"Unknown --mermaid value '{mode}'.");
    }
}

static IReadOnlyCollection<string>? TicketItems(Dictionary<string, string> options) =>
    options.TryGetValue("--ticket", out var ticket) ? ReportValidator.ExtractTicketItems(File.ReadAllText(ticket)) : null;

static int PrintIssues(IReadOnlyCollection<ValidationIssue> issues)
{
    foreach (var issue in issues) Console.Error.WriteLine(issue);
    var errors = issues.Count(i => i.Level == IssueLevel.Error);
    Console.Error.WriteLine(errors == 0 ? $"check passed ({issues.Count} warning(s))" : $"check failed: {errors} error(s)");
    return errors == 0 ? 0 : 1;
}

static int UsageError()
{
    Console.Error.WriteLine(Usage);
    return 2;
}
