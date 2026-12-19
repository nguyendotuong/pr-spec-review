using System.Text;

namespace PrReport;

public sealed class Html(Strings s, LinkBuilder links)
{
    public static string Esc(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var sb = new StringBuilder(value.Length);
        foreach (var c in value)
            sb.Append(c switch
            {
                '&' => "&amp;",
                '<' => "&lt;",
                '>' => "&gt;",
                '"' => "&quot;",
                '\'' => "&#39;",
                _ => c.ToString(),
            });
        return sb.ToString();
    }

    // Text with `backtick` spans rendered as code; a span that is a repo path (with optional :line) links to the PR's head commit.
    public string Inline(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var parts = text.Split('`');
        if (parts.Length % 2 == 0) return Esc(text);
        var sb = new StringBuilder();
        for (var i = 0; i < parts.Length; i++)
            sb.Append(i % 2 == 1 ? CodeSpan(parts[i]) : Esc(parts[i]));
        return sb.ToString();
    }

    // A location may be written with or without backticks.
    public string Location(string? text) =>
        text is not null && !text.Contains('`') && FileLocation.Parse(text) is not null ? CodeSpan(text.Trim()) : Inline(text);

    public string CodeSpan(string code)
    {
        var html = $"<code>{Esc(code)}</code>";
        if (FileLocation.Parse(code) is not { } location) return html;
        var url = links.File(location.Path, location.Line, location.End);
        return url is null ? html : $"<a href=\"{Esc(url)}\">{html}</a>";
    }

    public string Badge(string label, string cssClass) => $"<span class=\"badge {cssClass}\">{Esc(label)}</span>";

    public string Badge(string? value, string keyPrefix, IReadOnlyDictionary<string, string> classes)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        return classes.TryGetValue(value, out var css) ? Badge(s[$"{keyPrefix}.{value}"], css) : Badge(value, "na");
    }

    public string List(IEnumerable<string>? items)
    {
        var rows = (items ?? []).Where(i => !string.IsNullOrWhiteSpace(i)).ToList();
        return rows.Count == 0 ? Empty() : "<ul>" + string.Concat(rows.Select(i => $"<li>{Inline(i)}</li>")) + "</ul>";
    }

    public string Table(IEnumerable<string> headerKeys, IReadOnlyCollection<IEnumerable<string>> rows)
    {
        if (rows.Count == 0) return Empty();
        var head = string.Concat(headerKeys.Select(k => $"<th>{Esc(s[k])}</th>"));
        var body = string.Concat(rows.Select(r => "<tr>" + string.Concat(r.Select(c => $"<td>{c}</td>")) + "</tr>"));
        return $"<div class=\"wrap\"><table><thead><tr>{head}</tr></thead><tbody>{body}</tbody></table></div>";
    }

    public string Empty() => $"<p class=\"empty\">{Esc(s["none"])}</p>";

    public string Section(string anchor, string titleKey, string body) =>
        $"<section class=\"card\" id=\"{anchor}\"><h2>{Esc(s[titleKey])}</h2>{body}</section>";

}
