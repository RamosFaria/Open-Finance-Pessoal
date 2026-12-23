using Microsoft.Extensions.Configuration;
using OpenFinance.Api.Configuration;

namespace OpenFinance.Api.Data;

public static class DatabasePath
{
    public const string FileName = "openfinance.db";
    public const string DemoFileName = "openfinance-demo.db";

    public static string ResolveConnectionString(
        IConfiguration configuration,
        string contentRoot,
        bool demo)
    {
        var explicitPath = FirstNonEmpty(configuration["SQLITE_PATH"], configuration["SqlitePath"]);
        if (!string.IsNullOrWhiteSpace(explicitPath))
        {
            var fullPath = LocalPaths.ResolveAgainstRepo(explicitPath, contentRoot);
            EnsureDirectory(Path.GetDirectoryName(fullPath));
            return ConnectionStringForFile(fullPath);
        }

        var dataDir = LocalPaths.ResolveDataDirectory(configuration, contentRoot);
        EnsureDirectory(dataDir);
        var fileName = demo ? DemoFileName : FileName;
        return ConnectionStringForFile(Path.Combine(dataDir, fileName));
    }

    public static string ConnectionString(string projectDirectory, string fileName = FileName) =>
        ConnectionStringForFile(Path.Combine(projectDirectory, fileName));

    public static string ConnectionStringForFile(string databaseFile) =>
        $"Data Source={databaseFile}";

    // Usado pelo dotnet ef (design-time). Localiza a pasta do projeto a partir do assembly,
    // porque a pasta atual pode ser a raiz do repositório ou a pasta backend.
    public static string FindProjectDirectory()
    {
        var assemblyDirectory = Path.GetDirectoryName(typeof(DatabasePath).Assembly.Location)
            ?? throw new InvalidOperationException("Não foi possível localizar o assembly da API.");

        for (var dir = new DirectoryInfo(assemblyDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "OpenFinance.Api.csproj")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Não encontrei OpenFinance.Api.csproj acima do assembly.");
    }

    private static void EnsureDirectory(string? directory)
    {
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
}
