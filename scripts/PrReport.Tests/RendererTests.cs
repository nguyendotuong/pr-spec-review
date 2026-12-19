using System.Globalization;
using System.Text.RegularExpressions;

namespace PrReport.Tests;

public class RendererTests
{
    private static readonly DateTime Now = new(2026, 12, 19, 9, 30, 0);

    private static string Render(Report report, string lang = "en", MermaidSource? mermaid = null) =>
        ReportRenderer.Render(report, lang, mermaid ?? MermaidSource.Cdn, Now);

    [Theory]
    [InlineData("vi")]
    [InlineData("en")]
    public void Every_section_renders_in_both_languages(string lang)
    {
        var html = Render(TestReports.Full(), lang);
        foreach (var anchor in new[] { "rereview", "spec", "trace", "tests", "flow", "patterns", "security", "deploy", "perf", "checklists", "findings", "conclusion" })
            Assert.Contains($"id=\"{anchor}\"", html);
        Assert.Contains($"<html lang=\"{lang}\">", html);
    }

    [Fact]
    public void Header_counts_items_proven_by_a_test()
    {
        var report = TestReports.Full();
        var weakOnly = report with { TestQuality = report.TestQuality! with { Tests = [TestReports.Proves("A", "AC-1")] } };
        Assert.Contains("<b>2/2</b><span>AC proven by a test</span>", Render(report));
        Assert.Contains("<b>1/2</b><span>AC proven by a test</span>", Render(weakOnly));
    }

    [Fact]
    public void Useless_tests_are_listed_first_with_translated_signs()
    {
        var html = Render(TestReports.Full(), "vi");
        Assert.True(html.IndexOf("CacheTests.Get_returns_value", StringComparison.Ordinal) < html.IndexOf("HandlerTests.Returns_403", StringComparison.Ordinal));
        Assert.Contains("chỉ kiểm mock trả về / mock được gọi", html);
        Assert.Contains("❌ Vô dụng", html);
    }

    [Fact]
    public void Coverage_bypasses_show_whether_they_are_justified()
    {
        var html = Render(TestReports.Full());
        Assert.Contains("Coverage exclusion added", html);
        Assert.Contains("❌ Not justified", html);
        Assert.Contains("✅ Justified", html);
    }

    [Fact]
    public void No_bypass_says_so()
    {
        var report = TestReports.Full();
        Assert.Contains("No exclusion, suppression", Render(report with { TestQuality = report.TestQuality! with { Bypasses = [] } }));
    }

    [Fact]
    public void Sonar_gate_and_new_coverage_are_shown() =>
        Assert.Contains("Coverage on new code: <b>91%</b>", Render(TestReports.Full()));

    [Fact]
    public void English_severity_badge_is_singular()
    {
        var html = Render(TestReports.Full());
        Assert.Contains("<span class=\"badge bad\">Blocker</span>", html);
        Assert.DoesNotContain("<span class=\"badge bad\">Blockers</span>", html);
    }

    [Fact]
    public void Content_cannot_inject_script()
    {
        var html = Render(TestReports.Full() with { VerdictReason = "<script>alert(1)</script>" });
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html);
        Assert.DoesNotContain("<script>alert(1)", html);
    }

    [Fact]
    public void Shared_mermaid_is_referenced_not_embedded()
    {
        var html = Render(TestReports.Full(), mermaid: new MermaidSource("mermaid.min.js", null));
        Assert.Contains("<script src=\"mermaid.min.js\"></script>", html);
    }

    [Fact]
    public void Inline_mermaid_cannot_close_the_script_tag_early()
    {
        var html = Render(TestReports.Full(), mermaid: new MermaidSource(null, "var a='</script>';"));
        Assert.Contains("var a='<\\/script>';", html);
    }

    [Fact]
    public void No_mermaid_is_loaded_without_diagrams() =>
        Assert.DoesNotContain("mermaid.initialize", Render(TestReports.ValidHighRisk()));

    [Fact]
    public void Draft_comment_has_a_copy_button()
    {
        var html = Render(TestReports.Full());
        Assert.Contains("Please evict the cache.", html);
        Assert.Contains("<button class=\"copy\" data-done=\"Copied\">Copy</button>", html);
    }

    [Fact]
    public void Findings_location_links_to_the_head_commit() =>
        Assert.Contains("https://github.com/org/repo/blob/9f8e7d6c5b4a3f2e/src/Auth/PermissionCache.cs#L22", Render(TestReports.Full()));

    [Fact]
    public void Resolved_finding_shows_its_description_from_the_previous_report()
    {
        var previous = TestReports.Full() with { Findings = [new Finding { Id = "F-4", Severity = "major", Issue = "Exception message leaks in 500 responses" }] };
        Assert.Contains("F-4: Exception message leaks in 500 responses", ReportRenderer.Render(TestReports.Full(), "en", MermaidSource.Cdn, Now, previous));
    }

    // Test and file names have no spaces; without a break point they push the Status column out of the table.
    [Fact]
    public void Long_code_names_can_wrap_inside_tables_and_lists() =>
        Assert.Matches(@"td code,li code[^{]*\{[^}]*overflow-wrap:anywhere", Render(TestReports.Full()));

    [Fact]
    public void Three_gates_on_a_floor_do_not_overlap()
    {
        var floor = new Floor { Label = "F", Gates = [new Gate { Label = "A", State = "new" }, new Gate { Label = "B", State = "new" }, new Gate { Label = "C", State = "new" }] };
        var html = Render(TestReports.Full() with { Flow = new Flow { Analogy = new Analogy { After = new Building { Floors = [floor] } } } });
        var lefts = Regex.Matches(html, "class=\"an-gate[^\"]*\" data-gate=\"[^\"]+\" style=\"left:(?<x>[\\d.-]+)px")
            .Select(m => double.Parse(m.Groups["x"].Value, CultureInfo.InvariantCulture)).Order().ToList();
        Assert.Equal(3, lefts.Count);
        Assert.All(lefts.Zip(lefts.Skip(1)), pair => Assert.True(pair.Second - pair.First >= 34, $"{pair.First} and {pair.Second} overlap"));
    }

    [Fact]
    public void Re_review_lists_resolved_and_new_findings()
    {
        var html = Render(TestReports.Full());
        Assert.Contains("Resolved · 1", html);
        Assert.Contains("New · 1", html);
        Assert.Contains("F-2: Naming", html);
    }

    [Fact]
    public void Walk_through_stops_at_the_blocking_gate()
    {
        var report = TestReports.Full() with
        {
            Flow = new Flow
            {
                Analogy = new Analogy
                {
                    After = new Building
                    {
                        Floors =
                        [
                            new Floor { Label = "Gate", Gates = [new Gate { Label = "Permit", State = "new", Blocked = true }] },
                            new Floor { Label = "Floor 1", Gates = [new Gate { Label = "Second", State = "new" }] },
                        ],
                    },
                },
            },
        };
        var html = Render(report);
        Assert.Contains("after-0-0", html);
        Assert.Contains("data-gate=\"after-1-0\"", html);
        Assert.DoesNotContain("&quot;gate&quot;:&quot;after-1-0&quot;", html);
    }
}
