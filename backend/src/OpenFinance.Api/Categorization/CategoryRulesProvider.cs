namespace OpenFinance.Api.Categorization;

public interface ICategoryRulesProvider
{
    Task<CategoryRules> GetAsync(CancellationToken ct = default);
}

// Lê o JSON de categorias a cada uso. Assim, editar as regras vale na próxima sincronização, sem recompilar.
public sealed class FileCategoryRulesProvider(string path) : ICategoryRulesProvider
{
    public async Task<CategoryRules> GetAsync(CancellationToken ct = default)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Arquivo de regras de categoria não encontrado.", path);
        }

        var json = await File.ReadAllTextAsync(path, ct);
        return CategoryRules.FromJson(json);
    }
}
