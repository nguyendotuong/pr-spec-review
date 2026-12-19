using System.Runtime.CompilerServices;

namespace PrReport.Tests;

// Agents other than Claude Code read SKILL.md with strict YAML parsers and the Agent Skills limits.
public class SkillFrontmatterTests
{
    private static readonly string SkillDir = Path.GetFullPath(Path.Combine(SourceDir(), "..", ".."));

    private static string SourceDir([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    private static Dictionary<string, string> Frontmatter()
    {
        var lines = File.ReadAllLines(Path.Combine(SkillDir, "SKILL.md"));
        Assert.Equal("---", lines[0]);
        return lines.Skip(1).TakeWhile(l => l != "---")
            .Select(l => l.Split(':', 2))
            .ToDictionary(p => p[0], p => p[1].Trim());
    }

    [Fact]
    public void Name_matches_the_folder_and_the_spec_pattern()
    {
        var name = Frontmatter()["name"];
        Assert.Equal(Path.GetFileName(SkillDir), name);
        Assert.Matches("^[a-z0-9]+(-[a-z0-9]+)*$", name);
    }

    [Theory]
    [InlineData("description", 1024)]
    [InlineData("compatibility", 500)]
    public void Field_fits_the_spec_limit(string field, int max) =>
        Assert.InRange(Frontmatter()[field].Trim('"').Length, 1, max);

    [Fact]
    public void Unquoted_values_are_valid_yaml_scalars()
    {
        foreach (var (key, value) in Frontmatter().Where(f => !f.Value.StartsWith('"')))
        {
            Assert.DoesNotContain(": ", value);
            Assert.DoesNotContain(" #", value);
        }
    }
}
