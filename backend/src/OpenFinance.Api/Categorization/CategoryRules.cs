using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenFinance.Api.Categorization;

public sealed record Categorization(string Category, bool ExcludeFromTotals);

public sealed record CategoryInfo(string Name, bool ExcludeFromTotals);

// Regras de categorização por palavra-chave, carregadas de categories.json.
// A primeira regra que casar com a descrição vence. Sem casamento, usa a categoria da Pluggy (se houver) ou "Outros".
public sealed class CategoryRules
{
    public const string Fallback = "Outros";

    private readonly IReadOnlyList<CompiledRule> _rules;

    private CategoryRules(IReadOnlyList<CompiledRule> rules)
    {
        _rules = rules;
    }

    public static CategoryRules Empty { get; } = new CategoryRules([]);

    public IReadOnlyList<CategoryInfo> Categories =>
        _rules.Select(r => new CategoryInfo(r.Category, r.ExcludeFromTotals))
            .Append(new CategoryInfo(Fallback, false))
            .DistinctBy(c => c.Name)
            .ToList();

    public static CategoryRules FromJson(string json)
    {
        RulesFile? file;
        try
        {
            file = JsonSerializer.Deserialize<RulesFile>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("categories.json inválido: JSON mal formado.", ex);
        }

        var compiled = new List<CompiledRule>();
        foreach (var rule in file?.Rules ?? [])
        {
            if (string.IsNullOrWhiteSpace(rule.Category))
            {
                throw new InvalidDataException("Existe uma regra sem 'category' em categories.json.");
            }

            var keywords = (rule.Keywords ?? [])
                .Select(Normalize)
                .Where(k => k.Length > 0)
                .Distinct()
                .ToArray();

            if (keywords.Length == 0)
            {
                throw new InvalidDataException($"A regra '{rule.Category}' não tem palavras-chave.");
            }

            compiled.Add(new CompiledRule(rule.Category.Trim(), rule.ExcludeFromTotals, keywords));
        }

        return new CategoryRules(compiled);
    }

    public Categorization Categorize(string? description, string? pluggyCategory)
    {
        var text = Normalize(description ?? string.Empty);

        foreach (var rule in _rules)
        {
            if (rule.Keywords.Any(k => text.Contains(k, StringComparison.Ordinal)))
            {
                return new Categorization(rule.Category, rule.ExcludeFromTotals);
            }
        }

        if (!string.IsNullOrWhiteSpace(pluggyCategory))
        {
            var trimmed = pluggyCategory.Trim();
            if (string.Equals(trimmed, "Investments", StringComparison.OrdinalIgnoreCase))
            {
                return new Categorization("Investimentos", ExcludeFromTotals: true);
            }

            if (string.Equals(trimmed, "Same person transfer", StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, "Credit card payment", StringComparison.OrdinalIgnoreCase))
            {
                return new Categorization("Transferências", ExcludeFromTotals: true);
            }

            return new Categorization(trimmed, false);
        }

        return new Categorization(Fallback, false);
    }

    // Minúsculas, sem acentos e com espaços simples. Assim "PADARIA do Zé" casa com "padaria".
    public static string Normalize(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }

        return string.Join(
            ' ',
            builder.ToString().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record CompiledRule(string Category, bool ExcludeFromTotals, string[] Keywords);

    public sealed class RulesFile
    {
        public List<RuleItem>? Rules { get; set; }
    }

    public sealed class RuleItem
    {
        public string? Category { get; set; }
        public bool ExcludeFromTotals { get; set; }
        public List<string>? Keywords { get; set; }
    }
}
