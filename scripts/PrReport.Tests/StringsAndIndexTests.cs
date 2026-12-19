namespace PrReport.Tests;

public class StringsTests
{
    [Fact]
    public void Every_label_has_both_languages() =>
        Assert.All(Strings.Texts, t =>
        {
            Assert.False(string.IsNullOrWhiteSpace(t.Value.Vi), t.Key);
            Assert.False(string.IsNullOrWhiteSpace(t.Value.En), t.Key);
        });

    [Fact]
    public void Unknown_language_is_rejected() => Assert.Throws<ArgumentException>(() => new Strings("fr"));

    [Fact]
    public void Unknown_label_is_rejected() => Assert.Throws<KeyNotFoundException>(() => new Strings("en")["no.such.key"]);
}

public class IndexRendererTests
{
    [Fact]
    public void Rows_are_sorted_by_risk_and_link_relative_to_the_index()
    {
        var root = Path.Combine(Path.GetTempPath(), "pr-reviews", "repo");
        var low = TestReports.ValidHighRisk() with { Risk = "low", Pr = new PullRequest { Number = 1 } };
        var high = TestReports.ValidHighRisk() with { Pr = new PullRequest { Number = 2 } };

        var html = IndexRenderer.Render(
            [(Path.Combine(root, "PR-1", "abc.en.html"), low), (Path.Combine(root, "PR-2", "def.en.html"), high)],
            Path.Combine(root, "index.en.html"), "en", new DateTime(2026, 12, 19));

        Assert.True(html.IndexOf("#2</a>", StringComparison.Ordinal) < html.IndexOf("#1</a>", StringComparison.Ordinal));
        Assert.Contains("href=\"PR-2/def.en.html\"", html);
    }
}
