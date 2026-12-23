using Microsoft.Extensions.Configuration;

namespace OpenFinance.Api.Configuration;

// Localiza a raiz do repositório e os arquivos locais de configuração (.env, categorias, SQLite).
public static class LocalPaths
{
    public const string EnvFileName = ".env";
    public const string CategoriesRelativePath = "config/categories.json";

    public static string? FindRepoRoot(params string?[] startDirectories)
    {
        foreach (var start in startDirectories.Concat([Directory.GetCurrentDirectory(), AppContext.BaseDirectory]))
        {
            if (string.IsNullOrWhiteSpace(start))
            {
                continue;
            }

            for (var dir = new DirectoryInfo(Path.GetFullPath(start)); dir is not null; dir = dir.Parent)
            {
                if (File.Exists(Path.Combine(dir.FullName, ".env.example"))
                    && File.Exists(Path.Combine(dir.FullName, "docker-compose.yml")))
                {
                    return dir.FullName;
                }
            }
        }

        return null;
    }

    public static string ResolveCategoriesPath(IConfiguration configuration, string contentRoot)
    {
        var configured = FirstNonEmpty(
            configuration["CATEGORIES_PATH"],
            configuration["CategoriesPath"]);

        if (!string.IsNullOrWhiteSpace(configured))
        {
            return ResolveAgainstRepo(configured, contentRoot);
        }

        var repoRoot = FindRepoRoot(contentRoot);
        if (repoRoot is not null)
        {
            var repoCategories = Path.Combine(repoRoot, "config", "categories.json");
            if (File.Exists(repoCategories))
            {
                return repoCategories;
            }
        }

        var containerCategories = "/config/categories.json";
        if (File.Exists(containerCategories))
        {
            return containerCategories;
        }

        return Path.Combine(contentRoot, "categories.json");
    }

    public static string ResolveDataDirectory(IConfiguration configuration, string contentRoot)
    {
        var configured = FirstNonEmpty(
            configuration["DATA_DIR"],
            configuration["DataDir"]);

        if (!string.IsNullOrWhiteSpace(configured))
        {
            return ResolveAgainstRepo(configured, contentRoot);
        }

        if (Directory.Exists("/data") && IsRunningInContainer())
        {
            return "/data";
        }

        var repoRoot = FindRepoRoot(contentRoot);
        return repoRoot is not null
            ? Path.Combine(repoRoot, "data")
            : Path.Combine(contentRoot, "data");
    }

    public static string ResolveAgainstRepo(string path, string contentRoot)
    {
        if (Path.IsPathRooted(path))
        {
            return Path.GetFullPath(path);
        }

        var repoRoot = FindRepoRoot(contentRoot);
        var basis = repoRoot ?? contentRoot;
        return Path.GetFullPath(Path.Combine(basis, path));
    }

    public static bool IsRunningInContainer() =>
        string.Equals(
            Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"),
            "true",
            StringComparison.OrdinalIgnoreCase);

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
}
