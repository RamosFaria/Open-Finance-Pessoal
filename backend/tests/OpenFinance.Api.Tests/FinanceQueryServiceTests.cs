using OpenFinance.Api.Data;
using OpenFinance.Api.Data.Entities;
using OpenFinance.Api.Services;
using OpenFinance.Api.Tests.Helpers;

namespace OpenFinance.Api.Tests;

public class FinanceQueryServiceTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-11T12:00:00Z");

    [Fact]
    public async Task Balances_SumBankAccountsAndOpenInvoices()
    {
        var (conn, db) = TestDb.Create();
        using var _ = conn;
        await using var __ = db;
        await SeedAsync(db);

        var balances = await new FinanceQueryService(db).GetBalancesAsync();

        Assert.Equal(1500.75m, balances.BankBalanceTotal);
        Assert.Equal(450.00m, balances.CreditOpenInvoiceTotal);
        Assert.Equal(2, balances.Accounts.Count);
        Assert.Equal("****45-6", balances.Accounts.Single(a => a.Type == "BANK").MaskedNumber);
    }

    [Fact]
    public async Task MonthlySummary_SeparatesIncomeAndExpense_AndExcludesTransfers()
    {
        var (conn, db) = TestDb.Create();
        using var _ = conn;
        await using var __ = db;
        await SeedAsync(db);

        var summary = await new FinanceQueryService(db).GetMonthlySummaryAsync(new DateOnly(2026, 12, 1));

        // Entradas: salário 5000 + estorno no cartão 50 (novembro e a transferência ficam de fora).
        Assert.Equal(5050.00m, summary.Income);
        // Saídas: padaria 25,50 + compra no cartão 300. A transferência de 1000 não entra.
        Assert.Equal(325.50m, summary.Expenses);
        Assert.Equal(4724.50m, summary.Net);
        Assert.Equal(1000.00m, summary.ExcludedTotal);
        Assert.Equal(1, summary.PendingCount);

        var expenses = summary.ExpensesByCategory;
        Assert.Equal(["Compras", "Alimentação"], expenses.Select(c => c.Category));
        Assert.Equal(92.2m, expenses[0].SharePercent);
        Assert.Equal(7.8m, expenses[1].SharePercent);

        Assert.Equal(["Outros", "Compras"], summary.IncomeByCategory.Select(c => c.Category));
    }

    [Fact]
    public async Task Transactions_FiltersByPeriodCategoryAndKind_WithPaging()
    {
        var (conn, db) = TestDb.Create();
        using var _ = conn;
        await using var __ = db;
        await SeedAsync(db);
        var service = new FinanceQueryService(db);

        var byCategory = await service.GetTransactionsAsync(
            new TransactionFilter(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), "Compras", null, null, null, 50, 0));
        Assert.Equal(2, byCategory.Total);

        var expensesInDecember = await service.GetTransactionsAsync(
            new TransactionFilter(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), null, null, "expense", null, 50, 0));
        Assert.Equal(3, expensesInDecember.Total);

        var paged = await service.GetTransactionsAsync(
            new TransactionFilter(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), null, null, "expense", null, 1, 1));
        Assert.Equal(3, paged.Total);
        Assert.Single(paged.Items);
    }

    [Fact]
    public async Task SyncStatus_ReportsConsentExpired()
    {
        var (conn, db) = TestDb.Create();
        using var _ = conn;
        await using var __ = db;
        await SeedAsync(db);

        var status = await new FinanceQueryService(db).GetSyncStatusAsync();

        Assert.Equal(Now, status.LastSyncedAt);
        Assert.False(status.AnyConsentExpired);
        Assert.Single(status.Items);
    }

    private static async Task SeedAsync(OpenFinanceDbContext db)
    {
        db.Items.Add(new ItemEntity
        {
            Id = "item-1",
            ConnectorName = "MeuPluggy",
            Status = "UPDATED",
            ConsentExpired = false,
            LastSyncedAt = Now,
        });

        db.Accounts.Add(new AccountEntity
        {
            Id = "bank-1",
            ItemId = "item-1",
            Type = "BANK",
            Name = "Conta Corrente",
            MaskedNumber = "****45-6",
            CurrencyCode = "BRL",
            BalanceCents = 150075,
            UpdatedAt = Now,
        });

        db.Accounts.Add(new AccountEntity
        {
            Id = "card-1",
            ItemId = "item-1",
            Type = "CREDIT",
            Name = "Cartão",
            CurrencyCode = "BRL",
            BalanceCents = 45000,
            CreditLimitCents = 500000,
            UpdatedAt = Now,
        });

        db.Transactions.AddRange(
            Tx("tx-a", "bank-1", new DateOnly(2026, 12, 1), "Padaria", -2550, "expense", "Alimentação", false, "POSTED"),
            Tx("tx-b", "bank-1", new DateOnly(2026, 12, 5), "Salário", 500000, "income", "Outros", false, "POSTED"),
            Tx("tx-c", "bank-1", new DateOnly(2026, 12, 10), "Pagamento de fatura", -100000, "expense", "Transferências", true, "POSTED"),
            Tx("tx-d", "card-1", new DateOnly(2026, 12, 3), "Mercado Livre", 30000, "expense", "Compras", false, "PENDING"),
            Tx("tx-e", "card-1", new DateOnly(2026, 12, 4), "Estorno loja", -5000, "income", "Compras", false, "POSTED"),
            Tx("tx-f", "bank-1", new DateOnly(2026, 11, 30), "Padaria antiga", -99900, "expense", "Alimentação", false, "POSTED"));

        await db.SaveChangesAsync();
    }

    private static TransactionEntity Tx(
        string id,
        string accountId,
        DateOnly bookingDate,
        string description,
        long amountCents,
        string kind,
        string category,
        bool excluded,
        string status) => new()
    {
        Id = id,
        AccountId = accountId,
        BookingDate = bookingDate,
        Date = new DateTimeOffset(bookingDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
        Description = description,
        AmountCents = amountCents,
        CurrencyCode = "BRL",
        Status = status,
        AppCategory = category,
        Kind = kind,
        ExcludedFromTotals = excluded,
        SyncedAt = Now,
    };
}
