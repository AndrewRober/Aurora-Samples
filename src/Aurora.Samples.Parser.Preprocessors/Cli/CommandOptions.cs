namespace Aurora.Samples.Parser.Preprocessors.Cli;

internal sealed class CommandOptions
{
    private readonly Dictionary<string, string> _values;

    private CommandOptions(Dictionary<string, string> values)
    {
        _values = values;
    }

    public static CommandOptions Parse(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < args.Length; index++)
        {
            var token = args[index];
            if (!token.StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException($"Unexpected argument '{token}'. Options must use the --name value form.");
            }

            if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException($"Missing value for option '{token}'.");
            }

            values[token[2..]] = args[index + 1];
            index++;
        }

        return new CommandOptions(values);
    }

    public string RequirePath(string name)
    {
        var path = GetString(name);
        return Path.GetFullPath(path);
    }

    public int GetInt(string name, int defaultValue)
    {
        if (!_values.TryGetValue(name, out var value))
        {
            return defaultValue;
        }

        if (int.TryParse(value, out var parsed))
        {
            return parsed;
        }

        throw new ArgumentException($"Option '--{name}' expects an integer value.");
    }

    public string GetString(string name, string? defaultValue = null)
    {
        if (_values.TryGetValue(name, out var value))
        {
            return value;
        }

        if (defaultValue is not null)
        {
            return defaultValue;
        }

        throw new ArgumentException($"Option '--{name}' is required.");
    }
}
