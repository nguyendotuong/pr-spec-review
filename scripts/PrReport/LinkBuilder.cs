namespace PrReport;

// Builds links to a file or commit at the PR's head SHA on GitHub or Azure DevOps.
public sealed class LinkBuilder
{
    private readonly string? _host;
    private readonly string? _repoUrl;
    private readonly string? _sha;

    public LinkBuilder(string? host, string? repoUrl, string? sha)
    {
        _host = host;
        _repoUrl = repoUrl?.TrimEnd('/');
        _sha = sha;
    }

    public static LinkBuilder For(PullRequest pr)
    {
        var host = pr.Host ?? GuessHost(pr.Url);
        return new LinkBuilder(host, pr.RepoUrl ?? RepoUrlFromPrUrl(host, pr.Url), pr.HeadSha);
    }

    public string? File(string path, int? line, int? lineEnd)
    {
        if (_repoUrl is null || _sha is null) return null;
        var encoded = string.Join("/", path.TrimStart('/').Split('/').Select(Uri.EscapeDataString));
        return _host switch
        {
            "github" => $"{_repoUrl}/blob/{_sha}/{encoded}" + (line is null ? "" : $"#L{line}" + (lineEnd is null ? "" : $"-L{lineEnd}")),
            "azure-devops" => $"{_repoUrl}?path=/{encoded}&version=GC{_sha}"
                              + (line is null ? "" : $"&line={line}&lineEnd={lineEnd ?? line}&lineStartColumn=1&lineEndColumn=1000&lineStyle=plain")
                              + "&_a=contents",
            _ => null,
        };
    }

    public string? Commit() => _repoUrl is null || _sha is null || _host is null ? null : $"{_repoUrl}/commit/{_sha}";

    private static string? GuessHost(string? prUrl) => prUrl switch
    {
        null => null,
        _ when prUrl.Contains("github.com", StringComparison.OrdinalIgnoreCase) => "github",
        _ when prUrl.Contains("dev.azure.com", StringComparison.OrdinalIgnoreCase)
               || prUrl.Contains("visualstudio.com", StringComparison.OrdinalIgnoreCase) => "azure-devops",
        _ => null,
    };

    private static string? RepoUrlFromPrUrl(string? host, string? prUrl)
    {
        if (prUrl is null) return null;
        var marker = host switch { "github" => "/pull/", "azure-devops" => "/pullrequest/", _ => null };
        if (marker is null) return null;
        var index = prUrl.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        return index > 0 ? prUrl[..index] : null;
    }
}
