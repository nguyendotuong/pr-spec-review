using System.Text.Json;

namespace PrReport.Tests;

public class ReportJsonTests
{
    [Fact]
    public void Snake_case_fields_are_read()
    {
        var report = ReportJson.Parse("""
            { "pr": { "number": 7, "head_sha": "abc" }, "flow": { "class_diagram": "classDiagram" },
              "human_must_check": ["x"], "re_review": { "previous_sha": "def", "still_open": ["F-1"] } }
            """);

        Assert.Equal(7, report.Pr.Number);
        Assert.Equal("abc", report.Pr.HeadSha);
        Assert.Equal("classDiagram", report.Flow!.ClassDiagram);
        Assert.Equal(new[] { "x" }, report.HumanMustCheck);
        Assert.Equal(new[] { "F-1" }, report.ReReview!.StillOpen);
    }

    [Fact]
    public void A_misspelt_field_is_rejected() =>
        Assert.Throws<JsonException>(() => ReportJson.Parse("""{ "pr": { "number": 1 }, "class_diagrams": "x" }"""));

    [Fact]
    public void An_explicit_null_list_is_rejected() =>
        Assert.Throws<JsonException>(() => ReportJson.Parse("""{ "pr": { "number": 1 }, "findings": null }"""));

    [Fact]
    public void A_number_written_as_text_is_accepted() =>
        Assert.Equal(90, ReportJson.Parse("""{ "pr": { "number": "1" }, "findings": [ { "id": "F-1", "confidence": "90" } ] }""").Findings[0].Confidence);
}
