using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OpenFinance.Api.Categorization;
using OpenFinance.Api.Data;

namespace OpenFinance.Api.Tests.Helpers;

// SQLite em memória com as migrations reais aplicadas.
internal static class TestDb
{
    public static (SqliteConnection Connection, OpenFinanceDbContext Db) Create()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<OpenFinanceDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new OpenFinanceDbContext(options);
        db.Database.Migrate();
        return (connection, db);
    }
}

internal sealed class StaticRulesProvider(CategoryRules rules) : ICategoryRulesProvider
{
    public Task<CategoryRules> GetAsync(CancellationToken ct = default) => Task.FromResult(rules);
}

internal static class TestRules
{
    public const string Json = """
    {
      "rules": [
        { "category": "Transferências", "excludeFromTotals": true, "keywords": ["pagamento de fatura"] },
        { "category": "Compras", "keywords": ["mercado livre"] },
        { "category": "Alimentação", "keywords": ["padaria", "mercado"] }
      ]
    }
    """;

    public static CategoryRules Rules => CategoryRules.FromJson(Json);
}
