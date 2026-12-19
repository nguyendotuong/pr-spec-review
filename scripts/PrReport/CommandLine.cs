namespace PrReport;

// A misspelt option (`--tiket`) must fail: silently ignoring it would skip a check and still report "passed".
public static class CommandLine
{
    private static readonly Dictionary<string, string[]> OptionsByCommand = new()
    {
        ["check"] = ["--pair", "--ticket"],
        ["render"] = ["-o", "--lang", "--ticket", "--mermaid"],
        ["index"] = ["-o", "--lang"],
    };

    public static (List<string> Inputs, Dictionary<string, string> Options) Parse(string command, string[] args)
    {
        if (!OptionsByCommand.TryGetValue(command, out var allowed))
            throw new ArgumentException($"Unknown command '{command}'.");

        var inputs = new List<string>();
        var options = new Dictionary<string, string>();
        for (var i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith('-'))
            {
                inputs.Add(args[i]);
                continue;
            }

            var name = args[i] == "--output" ? "-o" : args[i];
            if (!allowed.Contains(name))
                throw new ArgumentException($"'{args[i]}' is not an option of {command}; use {string.Join(", ", allowed)}.");
            if (i + 1 >= args.Length)
                throw new ArgumentException($"Option {args[i]} needs a value.");
            if (!options.TryAdd(name, args[++i]))
                throw new ArgumentException($"Option {args[i - 1]} is given twice.");
        }
        return (inputs, options);
    }
}
