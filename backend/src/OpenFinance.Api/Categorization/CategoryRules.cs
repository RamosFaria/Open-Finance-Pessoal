using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenFinance.Api.Categorization;

public sealed record Categorization(string Category, bool ExcludeFromTotals);

public sealed record CategoryInfo(string Name, bool ExcludeFromTotals);

// Regras de categorização por palavra-chave, carregadas do JSON em config/categories.json.
// A primeira regra que casar com a descrição vence. Sem casamento, usa o mapa da categoria da Pluggy
// (se houver) ou a categoria de fallback configurada no arquivo.
public sealed class CategoryRules
{
    public const string DefaultFallback = "Outros";

    private readonly IReadOnlyList<CompiledRule> _rules;
    private readonly IReadOnlyDictionary<string, Categorization> _pluggyCategoryMap;
    private readonly string _fallback;

    private CategoryRules(
        IReadOnlyList<CompiledRule> rules,
        IReadOnlyDictionary<string, Categorization> pluggyCategoryMap,
        string fallback)
    {
        _rules = rules;
        _pluggyCategoryMap = pluggyCategoryMap;
        _fallback = fallback;
    }

    public static CategoryRules Empty { get; } = new(
        [],
        new Dictionary<string, Categorization>(StringComparer.OrdinalIgnoreCase),
        DefaultFallback);

    public IReadOnlyList<CategoryInfo> Categories =>
        _rules.Select(r => new CategoryInfo(r.Category, r.ExcludeFromTotals))
            .Concat(_pluggyCategoryMap.Values.Select(v => new CategoryInfo(v.Category, v.ExcludeFromTotals)))
            .Append(new CategoryInfo(_fallback, false))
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
            throw new InvalidDataException("Arquivo de categorias inválido: JSON mal formado.", ex);
        }

        var compiled = new List<CompiledRule>();
        foreach (var rule in file?.Rules ?? [])
        {
            if (string.IsNullOrWhiteSpace(rule.Category))
            {
                throw new InvalidDataException("Existe uma regra sem 'category' no arquivo de categorias.");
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

        var map = new Dictionary<string, Categorization>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in file?.PluggyCategoryMap ?? [])
        {
            if (string.IsNullOrWhiteSpace(entry.PluggyCategory) || string.IsNullOrWhiteSpace(entry.Category))
            {
                throw new InvalidDataException("Cada item de 'pluggyCategoryMap' precisa de 'pluggyCategory' e 'category'.");
            }

            map[entry.PluggyCategory.Trim()] = new Categorization(entry.Category.Trim(), entry.ExcludeFromTotals);
        }

        var fallback = string.IsNullOrWhiteSpace(file?.FallbackCategory)
            ? DefaultFallback
            : file!.FallbackCategory.Trim();

        return new CategoryRules(compiled, map, fallback);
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
            if (_pluggyCategoryMap.TryGetValue(trimmed, out var mapped))
            {
                return mapped;
            }

            return new Categorization(trimmed, false);
        }

        return new Categorization(_fallback, false);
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
        public string? FallbackCategory { get; set; }
        public List<PluggyCategoryMapItem>? PluggyCategoryMap { get; set; }
        public List<RuleItem>? Rules { get; set; }
    }

    public sealed class PluggyCategoryMapItem
    {
        public string? PluggyCategory { get; set; }
        public string? Category { get; set; }
        public bool ExcludeFromTotals { get; set; }
    }

    public sealed class RuleItem
    {
        public string? Category { get; set; }
        public bool ExcludeFromTotals { get; set; }
        public List<string>? Keywords { get; set; }
    }
}
