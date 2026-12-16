using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OpenFinance.Api.Categorization;
using OpenFinance.Api.Configuration;
using OpenFinance.Api.Data;
using OpenFinance.Api.Providers;
using OpenFinance.Api.Services;
using OpenFinance.Api.Tests.Helpers;

namespace OpenFinance.Api.Tests;

public class FakeProviderTests
{
    [Fact]
    public void DataProviderSelection_DefaultsToFakeWithoutCredentials_AndPluggyWithCredentials()
    {
        var empty = new PluggyOptions();
        var filled = new PluggyOptions { ClientId = "id", ClientSecret = "secret" };

        Assert.Equal(DataProviderMode.Fake, DataProviderSelection.Resolve(null, empty));
        Assert.Equal(DataProviderMode.Fake, DataProviderSelection.Resolve("", empty));
        Assert.Equal(DataProviderMode.Pluggy, DataProviderSelection.Resolve(null, filled));
        Assert.Equal(DataProviderMode.Fake, DataProviderSelection.Resolve("Fake", filled));
        Assert.Equal(DataProviderMode.Pluggy, DataProviderSelection.Resolve("Pluggy", empty));
        Assert.Throws<InvalidOperationException>(() => DataProviderSelection.Resolve("Outro", empty));
    }

    [Fact]
    public async Task FakeProvider_IsDeterministicForSameSeedAndDate()
    {
        var time = new FakeTime(DateTimeOffset.Parse("2026-12-20T15:00:00Z"));
        var a = new FakeProvider(time, seed: 2026);
        var b = new FakeProvider(time, seed: 2026);

        var txA = await a.GetTransactionsAsync("demo-acc-cartao");
        var txB = await b.GetTransactionsAsync("demo-acc-cartao");

        Assert.NotEmpty(txA);
        Assert.Equal(txA.Count, txB.Count);
        for (var i = 0; i < txA.Count; i++)
        {
            Assert.Equal(txA[i].Id, txB[i].Id);
            Assert.Equal(txA[i].Description, txB[i].Description);
            Assert.Equal(txA[i].Amount, txB[i].Amount);
            Assert.Equal(txA[i].Date, txB[i].Date);
        }
    }

    [Fact]
    public async Task FullFlow_WithFakeProvider_SyncsCategorizesAndSummarizesWithoutDuplicates()
    {
        var (conn, db) = TestDb.Create();
        using var _ = conn;
        await using var __ = db;

        var time = new FakeTime(DateTimeOffset.Parse("2026-12-25T15:00:00Z"));
        var provider = new FakeProvider(time, seed: 2026);

        var rulesPath = FindCategoriesJson();
        var rulesProvider = new FileCategoryRulesProvider(rulesPath);

        var sync = new SyncService(
            provider,
            db,
            rulesProvider,
            time,
            NullLogger<SyncService>.Instance);

        var first = await sync.SyncAllAsync();
        Assert.False(first.HasExpiredConsent);
        Assert.Equal(2, first.Items.Count);
        Assert.All(first.Items, item => Assert.Null(item.ErrorCode));
        Assert.True(first.Items.Sum(i => i.TransactionsAdded) > 40);

        // Segunda sincronização: idempotente, zero duplicatas.
        var second = await sync.SyncAllAsync();
        Assert.Equal(0, second.Items.Sum(i => i.TransactionsAdded));
        Assert.Equal(
            first.Items.Sum(i => i.TransactionsAdded),
            second.Items.Sum(i => i.TransactionsUpdated));

        var query = new FinanceQueryService(db);

        // Saldos
        var balances = await query.GetBalancesAsync();
        Assert.Equal(3, balances.Accounts.Count);
        Assert.True(balances.BankBalanceTotal > 0);
        Assert.True(balances.CreditOpenInvoiceTotal > 0);

        // Resumo mensal (mês anterior completo: 2026-11)
        var summary = await query.GetMonthlySummaryAsync(new DateOnly(2026, 11, 1));
        Assert.True(summary.Income > 0);
        Assert.True(summary.Expenses > 0);
        Assert.True(summary.ExcludedTotal > 0); // Pagamento de fatura + PIX mesma titularidade
        Assert.True(summary.ExpensesByCategory.Count >= 5);

        var categories = summary.ExpensesByCategory.Select(c => c.Category).ToHashSet();
        Assert.Contains("Moradia", categories);
        Assert.Contains("Alimentação", categories);
        Assert.Contains("Transporte", categories);
        Assert.Contains("Assinaturas", categories);

        // Nenhuma transação de Transferências deve entrar nas despesas por categoria.
        Assert.DoesNotContain("Transferências", categories);

        // Filtro por categoria
        var food = await query.GetTransactionsAsync(new TransactionFilter(
            From: new DateOnly(2026, 11, 1),
            To: new DateOnly(2026, 11, 30),
            Category: "Alimentação",
            AccountId: null,
            Kind: "expense",
            Search: null,
            Limit: 50,
            Offset: 0));
        Assert.True(food.Total > 0);
        Assert.All(food.Items, t => Assert.Equal("Alimentação", t.Category));

        Assert.Equal(2, await db.Items.CountAsync());
    }

    private static string FindCategoriesJson()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "src", "OpenFinance.Api", "categories.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("categories.json não encontrado acima do diretório de testes.");
    }
}
