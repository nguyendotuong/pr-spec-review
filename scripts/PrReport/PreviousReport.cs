namespace PrReport;

// Reports are saved as <sha7>.<lang>.json in one folder per PR, so a re-review finds the previous one next to it.
public static class PreviousReport
{
    public static string? PathFor(string reportPath, Report report)
    {
        var sha = report.ReReview?.PreviousSha;
        if (string.IsNullOrWhiteSpace(sha) || sha.Length < 7) return null;
        var lang = report.Lang ?? Path.GetExtension(Path.GetFileNameWithoutExtension(reportPath)).TrimStart('.');
        var folder = Path.GetDirectoryName(Path.GetFullPath(reportPath))!;
        return Path.Combine(folder, $"{sha[..7]}.{lang}.json");
    }

    public static Report? Find(string reportPath, Report report) =>
        PathFor(reportPath, report) is { } path && File.Exists(path) ? ReportJson.Load(path) : null;
}
