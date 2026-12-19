namespace PrReport.Tests;

public class HtmlTests
{
    private const string Sha = "9f8e7d6c5b";

    private static Html GitHub() => new(new Strings("en"), new LinkBuilder("github", "https://github.com/org/repo", Sha));

    [Fact]
    public void Special_characters_are_escaped() =>
        Assert.Equal("&lt;script&gt;&amp;&quot;&#39;", Html.Esc("<script>&\"'"));

    [Fact]
    public void Vietnamese_text_is_kept_as_is() => Assert.Equal("Đổi role có hiệu lực ngay", Html.Esc("Đổi role có hiệu lực ngay"));

    [Fact]
    public void Backtick_spans_become_escaped_code() =>
        Assert.Equal("Uses <code>Result&lt;T&gt;</code> here", GitHub().Inline("Uses `Result<T>` here"));

    [Fact]
    public void Unbalanced_backtick_keeps_the_literal_text() =>
        Assert.Equal("a `b", GitHub().Inline("a `b"));

    [Fact]
    public void Repo_path_with_line_links_to_the_head_commit_on_github() =>
        Assert.Equal(
            $"<a href=\"https://github.com/org/repo/blob/{Sha}/src/Auth/PermissionCache.cs#L22-L30\"><code>src/Auth/PermissionCache.cs:22-30</code></a>",
            GitHub().Inline("`src/Auth/PermissionCache.cs:22-30`"));

    [Fact]
    public void Repo_path_links_to_azure_devops_with_line_range()
    {
        var html = new Html(new Strings("en"), new LinkBuilder("azure-devops", "https://dev.azure.com/org/proj/_git/repo", Sha));
        Assert.Contains(
            $"https://dev.azure.com/org/proj/_git/repo?path=/src/Api/X.cs&amp;version=GC{Sha}&amp;line=5&amp;lineEnd=5",
            html.Inline("`src/Api/X.cs:5`"));
    }

    [Fact]
    public void Root_file_with_a_line_is_linked() =>
        Assert.Contains($"blob/{Sha}/sonar-project.properties#L12", GitHub().Inline("`sonar-project.properties:12`"));

    [Fact]
    public void Identifier_that_looks_like_a_file_is_not_linked() =>
        Assert.Equal("<code>Orders.Approve</code>", GitHub().Inline("`Orders.Approve`"));

    [Fact]
    public void Next_js_route_folders_are_encoded_in_the_link() =>
        Assert.Contains($"blob/{Sha}/src/app/%28admin%29/orders/%5Bid%5D/page.tsx#L42",
            GitHub().Inline("`src/app/(admin)/orders/[id]/page.tsx:42`"));

    [Fact]
    public void Location_without_backticks_is_linked() =>
        Assert.StartsWith("<a href=", GitHub().Location("src/Auth/PermissionCache.cs:22"));

    [Fact]
    public void Prose_location_is_not_linked() =>
        Assert.Equal("Liquibase changeset rbac-002", GitHub().Location("Liquibase changeset rbac-002"));

    [Fact]
    public void No_link_without_repository() =>
        Assert.Equal("<code>src/A.cs:1</code>", new Html(new Strings("en"), new LinkBuilder(null, null, null)).Inline("`src/A.cs:1`"));

    [Theory]
    [InlineData("https://github.com/org/repo/pull/512", "https://github.com/org/repo/blob/abc/src/A.cs#L1")]
    [InlineData("https://dev.azure.com/org/proj/_git/repo/pullrequest/42",
        "https://dev.azure.com/org/proj/_git/repo?path=/src/A.cs&version=GCabc&line=1&lineEnd=1&lineStartColumn=1&lineEndColumn=1000&lineStyle=plain&_a=contents")]
    public void Repository_and_host_are_derived_from_the_pr_url(string prUrl, string expected) =>
        Assert.Equal(expected, LinkBuilder.For(new PullRequest { Url = prUrl, HeadSha = "abc" }).File("src/A.cs", 1, null));
}
