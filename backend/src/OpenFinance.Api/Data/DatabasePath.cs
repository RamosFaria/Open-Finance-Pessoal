namespace OpenFinance.Api.Data;

public static class DatabasePath
{
    public const string FileName = "openfinance.db";
    public const string DemoFileName = "openfinance-demo.db";

    // Caminho absoluto: o banco fica sempre na pasta do projeto da API,
    // não na pasta de onde o comando foi executado.
    public static string ConnectionString(string projectDirectory, string fileName = FileName) =>
        $"Data Source={Path.Combine(projectDirectory, fileName)}";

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
}
