namespace PrReport.Tests;

public class ParityValidatorTests
{
    [Fact]
    public void Identical_reports_have_no_issues() =>
        Assert.Empty(ParityValidator.Compare(TestReports.Full(), TestReports.Full()));

    [Fact]
    public void Translated_units_and_number_separators_are_equal()
    {
        var vi = WithMetric(new Metric { Name = "Throughput", Base = "1.980 req/s", Head = "1.610 req/s", Delta = "+2,7 điểm", Verdict = "worse" });
        var en = WithMetric(new Metric { Name = "Throughput", Base = "1,980 req/s", Head = "1,610 req/s", Delta = "+2.7 pt", Verdict = "worse" });
        Assert.Empty(ParityValidator.Compare(vi, en));
    }

    [Theory]
    [InlineData("+76%", "-76%")]
    [InlineData("10.5 ms", "1.05 ms")]
    [InlineData("1.2 s", "12 ms")]
    public void A_flipped_sign_or_moved_decimal_point_is_an_error(string vi, string en) =>
        Assert.NotEqual(ParityValidator.Numbers(vi), ParityValidator.Numbers(en));

    [Theory]
    [InlineData("1.980 req/s", "1,980 req/s")]
    [InlineData("+2,7 điểm", "+2.7 pt")]
    [InlineData("3,2 ms", "3.2 ms")]
    [InlineData("dòng 40-52", "lines 40-52")]
    public void Locale_formats_of_the_same_number_are_equal(string vi, string en) =>
        Assert.Equal(ParityValidator.Numbers(vi), ParityValidator.Numbers(en));

    [Fact]
    public void Translated_words_around_code_are_ignored()
    {
        var vi = TestReports.Full() with { Traceability = [TestReports.Trace("AC-1") with { Test = "— (chưa có test)" }, TestReports.Trace("AC-2")] };
        var en = TestReports.Full() with { Traceability = [TestReports.Trace("AC-1") with { Test = "— (no test yet)" }, TestReports.Trace("AC-2")] };
        Assert.Empty(ParityValidator.Compare(vi, en));
    }

    [Fact]
    public void A_different_path_is_an_error()
    {
        var en = TestReports.Full() with { Traceability = [TestReports.Trace("AC-1") with { Code = "`src/Auth/Other.cs:10`" }, TestReports.Trace("AC-2")] };
        Assert.Contains(ParityValidator.Compare(TestReports.Full(), en), i => i.Path == "traceability[0]");
    }

    [Fact]
    public void A_changed_number_is_an_error()
    {
        var vi = WithMetric(new Metric { Name = "p95", Base = "41 ms", Head = "72 ms", Delta = "+76%", Verdict = "worse" });
        var en = WithMetric(new Metric { Name = "p95", Base = "41 ms", Head = "73 ms", Delta = "+76%", Verdict = "worse" });
        Assert.Contains(ParityValidator.Compare(vi, en), i => i.Path.StartsWith("performance.benchmarks"));
    }

    [Fact]
    public void A_different_status_is_an_error()
    {
        var en = TestReports.Full() with { Traceability = [TestReports.Trace("AC-1"), TestReports.Trace("AC-2", "partial")] };
        Assert.Contains(ParityValidator.Compare(TestReports.Full(), en), i => i.Path == "traceability[1]");
    }

    [Fact]
    public void A_different_test_verdict_is_an_error()
    {
        var full = TestReports.Full();
        var tests = full.TestQuality!.Tests.Select((t, i) => i == 2 ? t with { Verdict = "proves", Smells = [] } : t).ToList();
        var en = full with { TestQuality = full.TestQuality with { Tests = tests } };
        Assert.Contains(ParityValidator.Compare(full, en), i => i.Path == "test_quality[5]");
    }

    [Fact]
    public void A_dropped_finding_is_an_error()
    {
        var full = TestReports.Full();
        var en = full with { Findings = full.Findings.Take(1).ToList() };
        Assert.Contains(ParityValidator.Compare(full, en), i => i.Path == "findings");
    }

    [Fact]
    public void A_different_verdict_is_an_error() =>
        Assert.Contains(ParityValidator.Compare(TestReports.Full(), TestReports.Full() with { Verdict = "ready" }), i => i.Path == "verdict");

    private static Report WithMetric(Metric metric) => TestReports.ValidHighRisk() with
    {
        Performance = new Performance
        {
            Benchmarks = [new Benchmark { Scenario = "s", Level = "api", Measured = true, Runs = 1, Evidence = ["e"], Metrics = [metric] }],
        },
    };
}
