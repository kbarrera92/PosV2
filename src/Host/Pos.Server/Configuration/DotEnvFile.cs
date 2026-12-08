namespace Pos.Server.Configuration;

/// <summary>
/// Loads the repository's <c>.env</c>, the same file <c>docker compose</c> reads. For development
/// only (decision D169); variables already defined win over the file.
/// </summary>
public static class DotEnvFile
{
    public static void LoadFromRepository(string startDirectory)
    {
        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            if (!File.Exists(Path.Combine(directory.FullName, "Pos.slnx")))
            {
                continue;
            }

            var path = Path.Combine(directory.FullName, ".env");
            if (File.Exists(path))
            {
                foreach (var (name, value) in Parse(File.ReadAllLines(path)))
                {
                    if (Environment.GetEnvironmentVariable(name) is null)
                    {
                        Environment.SetEnvironmentVariable(name, value);
                    }
                }
            }

            return;
        }
    }

    public static IReadOnlyDictionary<string, string> Parse(IEnumerable<string> lines)
    {
        var values = new Dictionary<string, string>();

        foreach (var line in lines.Select(l => l.Trim()))
        {
            var separator = line.IndexOf('=');
            if (line.StartsWith('#') || separator <= 0)
            {
                continue;
            }

            values[line[..separator].TrimEnd()] = Unwrap(line[(separator + 1)..].Trim());
        }

        return values;
    }

    // Same reading as docker compose: quotes are removed; unquoted values may end in " #comment".
    private static string Unwrap(string value)
    {
        if (value.Length >= 2 && value[0] is '"' or '\'' && value[^1] == value[0])
        {
            return value[1..^1];
        }

        var comment = value.IndexOf(" #", StringComparison.Ordinal);
        return comment < 0 ? value : value[..comment].TrimEnd();
    }
}
