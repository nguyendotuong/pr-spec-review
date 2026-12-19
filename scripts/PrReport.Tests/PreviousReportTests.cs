namespace PrReport.Tests;

public class PreviousReportTests
{
    [Fact]
    public void Previous_report_is_looked_up_next_to_this_one_by_sha_and_language()
    {
        var report = TestReports.ValidHighRisk() with { Lang = "vi", ReReview = new ReReview { PreviousSha = "4c3b2a1d0e" } };
        var path = PreviousReport.PathFor(Path.Combine("reviews", "PR-512", "9f8e7d6.vi.json"), report);
        Assert.Equal(Path.GetFullPath(Path.Combine("reviews", "PR-512", "4c3b2a1.vi.json")), path);
    }

    [Fact]
    public void No_re_review_means_no_previous_report() =>
        Assert.Null(PreviousReport.PathFor("9f8e7d6.vi.json", TestReports.ValidHighRisk()));
}
