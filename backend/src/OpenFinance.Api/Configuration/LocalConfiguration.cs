namespace OpenFinance.Api.Configuration;

// Carrega o .env local e traduz as chaves amigáveis (CLIENT_ID, ITEM_IDS...) para a configuração do ASP.NET Core.
public static class LocalConfiguration
{
    public static void ApplyToEnvironment(string? startDirectory = null)
    {
        var repoRoot = LocalPaths.FindRepoRoot(startDirectory, Directory.GetCurrentDirectory(), AppContext.BaseDirectory);
        if (repoRoot is null)
        {
            MapAliases();
            ExpandItemIds();
            return;
        }

        LoadDotEnv(Path.Combine(repoRoot, LocalPaths.EnvFileName));
        MapAliases();
        ExpandItemIds();

        SetIfMissing("REPO_ROOT", repoRoot);
        SetIfMissing("CategoriesPath", Path.Combine(repoRoot, "config", "categories.json"));
        SetIfMissing("DataDir", Path.Combine(repoRoot, "data"));
    }

    public static void LoadDotEnv(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#') || !line.Contains('='))
            {
                continue;
            }

            var separator = line.IndexOf('=');
            var key = line[..separator].Trim();
            var value = Unquote(line[(separator + 1)..].Trim());
            if (key.Length == 0)
            {
                continue;
            }

            SetIfMissing(key, value);
        }
    }

    public static IReadOnlyList<string> ParseItemIds(string? raw) =>
        (raw ?? string.Empty)
            .Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(id => id.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static void MapAliases()
    {
        CopyAlias("DATA_PROVIDER", "DataProvider");
        CopyAlias("CLIENT_ID", "Pluggy__ClientId");
        CopyAlias("CLIENT_SECRET", "Pluggy__ClientSecret");
        CopyAlias("PLUGGY_BASE_URL", "Pluggy__BaseUrl");
        CopyAlias("CATEGORIES_PATH", "CategoriesPath");
        CopyAlias("DATA_DIR", "DataDir");
        CopyAlias("SQLITE_PATH", "SqlitePath");
    }

    private static void ExpandItemIds()
    {
        var ids = ParseItemIds(Environment.GetEnvironmentVariable("ITEM_IDS"));
        if (ids.Count == 0)
        {
            return;
        }

        for (var i = 0; i < ids.Count; i++)
        {
            SetIfMissing($"Pluggy__ItemIds__{i}", ids[i]);
        }
    }

    private static void CopyAlias(string from, string to)
    {
        var value = Environment.GetEnvironmentVariable(from);
        if (!string.IsNullOrWhiteSpace(value))
        {
            SetIfMissing(to, value);
        }
    }

    private static void SetIfMissing(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key)))
        {
            Environment.SetEnvironmentVariable(key, value);
        }
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2
            && ((value.StartsWith('"') && value.EndsWith('"'))
                || (value.StartsWith('\'') && value.EndsWith('\''))))
        {
            return value[1..^1];
        }

        return value;
    }
}
