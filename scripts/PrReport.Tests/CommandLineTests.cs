namespace PrReport.Tests;

public class CommandLineTests
{
    [Fact]
    public void Inputs_and_options_are_split()
    {
        var (inputs, options) = CommandLine.Parse("render", ["a.json", "--output", "a.html", "--lang", "en"]);
        Assert.Equal(new[] { "a.json" }, inputs);
        Assert.Equal("a.html", options["-o"]);
        Assert.Equal("en", options["--lang"]);
    }

    [Fact]
    public void Misspelt_option_is_rejected() =>
        Assert.Contains("'--tiket' is not an option of check", Assert.Throws<ArgumentException>(() => CommandLine.Parse("check", ["a.json", "--tiket", "t.md"])).Message);

    [Fact]
    public void Option_of_another_command_is_rejected() =>
        Assert.Throws<ArgumentException>(() => CommandLine.Parse("render", ["a.json", "-o", "a.html", "--pair", "b.json"]));

    [Fact]
    public void Option_without_value_is_rejected() =>
        Assert.Throws<ArgumentException>(() => CommandLine.Parse("check", ["a.json", "--ticket"]));

    [Fact]
    public void Option_given_twice_is_rejected() =>
        Assert.Throws<ArgumentException>(() => CommandLine.Parse("render", ["a.json", "-o", "a.html", "--output", "b.html"]));

    [Fact]
    public void Unknown_command_is_rejected() => Assert.Throws<ArgumentException>(() => CommandLine.Parse("lint", ["a.json"]));
}
