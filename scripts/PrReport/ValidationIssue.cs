namespace PrReport;

public enum IssueLevel { Error, Warning }

public sealed record ValidationIssue(IssueLevel Level, string Path, string Message)
{
    public override string ToString() => $"{(Level == IssueLevel.Error ? "error" : "warning")}: {Path}: {Message}";
}

internal sealed class IssueList : List<ValidationIssue>
{
    public void Error(string path, string message) => Add(new ValidationIssue(IssueLevel.Error, path, message));

    public void Warn(string path, string message) => Add(new ValidationIssue(IssueLevel.Warning, path, message));

    public void RequireOneOf(string path, string? value, IReadOnlyCollection<string> allowed)
    {
        if (value is null || !allowed.Contains(value))
            Error(path, $"'{value}' must be one of: {string.Join(", ", allowed)}");
    }

    public void OptionalOneOf(string path, string? value, IReadOnlyCollection<string> allowed)
    {
        if (!string.IsNullOrWhiteSpace(value))
            RequireOneOf(path, value, allowed);
    }
}
