using System.Text.RegularExpressions;

namespace PrReport;

// A repo-relative file reference written in backticks, such as `src/app/(admin)/[id]/page.tsx:42` or `sonar-project.properties:12`.
public sealed partial record FileLocation(string Path, int? Line, int? End)
{
    public static FileLocation? Parse(string text)
    {
        var match = LocationRegex().Match(text.Trim());
        if (!match.Success) return null;

        var path = match.Groups["path"].Value;
        var segments = path.Split('/');
        if (segments.Any(segment => segment is "" or "." or "..")) return null;

        var line = ToInt(match.Groups["line"]);
        var hasExtension = ExtensionRegex().IsMatch(segments[^1]);
        // Without a folder or a line, identifiers such as `Orders.Approve` or `async/await` would become broken links.
        var isFile = segments.Length > 1 ? hasExtension || line is not null : hasExtension && line is not null;
        return isFile ? new FileLocation(path, line, ToInt(match.Groups["end"])) : null;
    }

    private static int? ToInt(Group group) => group.Success ? int.Parse(group.Value) : null;

    [GeneratedRegex(@"^(?<path>[\w.\-()\[\]@+/]+)(?::(?<line>\d+)(?:-(?<end>\d+))?)?$")]
    private static partial Regex LocationRegex();

    [GeneratedRegex(@"\.[A-Za-z0-9]+$")]
    private static partial Regex ExtensionRegex();
}
