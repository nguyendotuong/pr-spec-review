using System.Text.Json;
using System.Text.Json.Serialization;

namespace PrReport;

public static class ReportJson
{
    // Unknown properties fail so that a typo (e.g. "class_diagrams") is caught instead of silently dropped.
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static Report Parse(string json) =>
        JsonSerializer.Deserialize<Report>(json, Options) ?? throw new JsonException("The report JSON is empty.");

    public static Report Load(string path) => Parse(File.ReadAllText(path));
}
