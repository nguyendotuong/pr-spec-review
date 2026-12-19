namespace PrReport;

// How the page loads Mermaid: from the CDN, from a shared file next to the reports, or embedded.
public sealed record MermaidSource(string? ScriptSrc, string? InlineScript)
{
    public static readonly MermaidSource Cdn = new(Assets.MermaidCdn, null);
}

public static class Page
{
    public static string Build(string lang, string title, string body, MermaidSource? mermaid, bool withAnalogy, bool withCopy)
    {
        var scripts = "";
        if (withAnalogy) scripts += $"<script>{Assets.AnalogyJs}</script>";
        if (withCopy) scripts += $"<script>{Assets.CopyJs}</script>";
        if (mermaid is not null)
        {
            scripts += mermaid.InlineScript is not null
                ? $"<script>{mermaid.InlineScript.Replace("</script", "<\\/script", StringComparison.OrdinalIgnoreCase)}</script>"
                : $"<script src=\"{Html.Esc(mermaid.ScriptSrc)}\"></script>";
            scripts += $"<script>{Assets.MermaidInit}</script>";
        }

        return $"<!DOCTYPE html><html lang=\"{lang}\"><head><meta charset=\"utf-8\">"
               + "<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">"
               + $"<title>{Html.Esc(title)}</title><style>{Assets.Css}{(withAnalogy ? Assets.AnalogyCss : "")}</style></head>"
               + $"<body><main>{body}</main>{scripts}</body></html>";
    }
}
