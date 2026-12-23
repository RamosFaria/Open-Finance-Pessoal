using OpenFinance.Api.Categorization;

namespace OpenFinance.Api.Tests;

public class CategoryRulesTests
{
    [Fact]
    public void Categorize_IgnoresCaseAndAccents()
    {
        var result = TestRulesFor("""{ "rules": [ { "category": "Alimentação", "keywords": ["café"] } ] }""")
            .Categorize("CAFE DA ESQUINA", null);

        Assert.Equal("Alimentação", result.Category);
        Assert.False(result.ExcludeFromTotals);
    }

    [Fact]
    public void Categorize_FirstMatchingRuleWins()
    {
        // "mercado livre" contém "mercado": a regra de Compras vem antes, então vence.
        var rules = TestRulesFor("""
            { "rules": [
                { "category": "Compras", "keywords": ["mercado livre"] },
                { "category": "Alimentação", "keywords": ["mercado"] }
            ] }
            """);

        Assert.Equal("Compras", rules.Categorize("MERCADO LIVRE*123", null).Category);
        Assert.Equal("Alimentação", rules.Categorize("MERCADO CENTRAL", null).Category);
    }

    [Fact]
    public void Categorize_ReturnsExcludeFlag_ForTransfers()
    {
        var result = TestRulesFor("""
            { "rules": [ { "category": "Transferências", "excludeFromTotals": true, "keywords": ["pagamento de fatura"] } ] }
            """)
            .Categorize("Pagamento de fatura cartao", null);

        Assert.Equal("Transferências", result.Category);
        Assert.True(result.ExcludeFromTotals);
    }

    [Fact]
    public void Categorize_FallsBackToPluggyCategory_ThenOutros()
    {
        var rules = TestRulesFor("""{ "rules": [ { "category": "Saúde", "keywords": ["farmacia"] } ] }""");

        Assert.Equal("Transporte", rules.Categorize("Posto Shell", "Transporte").Category);
        Assert.Equal("Outros", rules.Categorize("Posto Shell", "   ").Category);
        Assert.Equal("Outros", rules.Categorize(null, null).Category);
    }

    [Theory]
    [InlineData("BANK", -10, "expense")]
    [InlineData("BANK", 10, "income")]
    [InlineData("CREDIT", 10, "expense")]
    [InlineData("CREDIT", -10, "income")]
    public void TransactionKind_UsesAccountTypeAndSign(string accountType, decimal amount, string expected)
    {
        Assert.Equal(expected, TransactionKind.From(accountType, amount));
    }

    [Fact]
    public void FromJson_RejectsRuleWithoutKeywords()
    {
        Assert.Throws<InvalidDataException>(() =>
            CategoryRules.FromJson("""{ "rules": [ { "category": "Vazio", "keywords": [] } ] }"""));
    }

    [Fact]
    public void FromJson_UsesConfiguredPluggyMapAndFallback()
    {
        var rules = TestRulesFor("""
            {
              "fallbackCategory": "Sem categoria",
              "pluggyCategoryMap": [
                { "pluggyCategory": "Investments", "category": "Investimentos", "excludeFromTotals": true }
              ],
              "rules": [ { "category": "Saúde", "keywords": ["farmacia"] } ]
            }
            """);

        var mapped = rules.Categorize("Aplicacao CDB", "Investments");
        Assert.Equal("Investimentos", mapped.Category);
        Assert.True(mapped.ExcludeFromTotals);
        Assert.Equal("Sem categoria", rules.Categorize("xyz", null).Category);
    }

    [Fact]
    public void FromJson_RejectsRuleWithoutCategory()
    {
        Assert.Throws<InvalidDataException>(() =>
            CategoryRules.FromJson("""{ "rules": [ { "keywords": ["x"] } ] }"""));
    }

    private static CategoryRules TestRulesFor(string json) => CategoryRules.FromJson(json);
}
