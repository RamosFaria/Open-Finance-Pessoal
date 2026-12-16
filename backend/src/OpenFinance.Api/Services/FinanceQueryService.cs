using Microsoft.EntityFrameworkCore;
using OpenFinance.Api.Categorization;
using OpenFinance.Api.Data;
using OpenFinance.Api.Data.Entities;

namespace OpenFinance.Api.Services;

// Consultas da API final. Lê apenas o SQLite local (os dados vêm da sincronização).
public sealed class FinanceQueryService(OpenFinanceDbContext db)
{
    public async Task<BalancesDto> GetBalancesAsync(CancellationToken ct = default)
    {
        var rows = await db.Accounts.AsNoTracking()
            .OrderBy(a => a.Type)
            .ThenBy(a => a.Name)
            .Select(a => new AccountRow(
                a.Id,
                a.ItemId,
                a.Item.ConnectorName,
                a.Type,
                a.Subtype,
                a.Name,
                a.MaskedNumber,
                a.CurrencyCode,
                a.BalanceCents,
                a.CreditLimitCents,
                a.AvailableCreditLimitCents,
                a.BalanceDueDate,
                a.UpdatedAt))
            .ToListAsync(ct);

        var accounts = rows.Select(a => new AccountBalanceDto(
            a.Id,
            a.ItemId,
            a.ConnectorName,
            a.Type,
            a.Subtype,
            a.Name,
            a.MaskedNumber,
            a.CurrencyCode,
            Money.FromCents(a.BalanceCents),
            Money.FromCents(a.CreditLimitCents),
            Money.FromCents(a.AvailableCreditLimitCents),
            a.BalanceDueDate,
            a.UpdatedAt)).ToList();

        var bankTotal = rows.Where(a => a.Type == "BANK").Sum(a => a.BalanceCents ?? 0);
        var creditTotal = rows.Where(a => a.Type == "CREDIT").Sum(a => a.BalanceCents ?? 0);
        DateTimeOffset? asOf = rows.Count == 0 ? null : rows.Max(a => a.UpdatedAt);

        return new BalancesDto(
            asOf,
            accounts,
            Money.FromCents(bankTotal),
            Money.FromCents(creditTotal));
    }

    public async Task<TransactionPageDto> GetTransactionsAsync(TransactionFilter filter, CancellationToken ct = default)
    {
        var query = ApplyFilter(db.Transactions.AsNoTracking(), filter);

        var total = await query.CountAsync(ct);

        var rows = await query
            // SQLite não ordena DateTimeOffset no SQL; ordenamos pelo dia do lançamento (DateOnly) e pelo ID.
            .OrderByDescending(t => t.BookingDate)
            .ThenBy(t => t.Id)
            .Skip(filter.Offset)
            .Take(filter.Limit)
            .Select(t => new TransactionRow(
                t.Id,
                t.AccountId,
                t.BookingDate,
                t.Date,
                t.Description,
                t.AmountCents,
                t.CurrencyCode,
                t.Kind,
                t.AppCategory,
                t.Category,
                t.Status,
                t.ExcludedFromTotals,
                t.Account != null ? (t.Account.Name ?? t.Account.Subtype) : null,
                t.Account != null ? t.Account.Type : null))
            .ToListAsync(ct);

        var items = rows.Select(r => new TransactionDto(
            r.Id,
            r.AccountId,
            r.BookingDate,
            r.Date,
            r.Description,
            Money.FromCents(r.AmountCents),
            r.CurrencyCode,
            r.Kind,
            r.AppCategory,
            r.PluggyCategory,
            r.Status,
            r.ExcludedFromTotals,
            r.AccountName,
            r.AccountType)).ToList();

        return new TransactionPageDto(total, filter.Limit, filter.Offset, items);
    }

    public async Task<MonthlySummaryDto> GetMonthlySummaryAsync(DateOnly monthStart, CancellationToken ct = default)
    {
        var from = new DateOnly(monthStart.Year, monthStart.Month, 1);
        var to = from.AddMonths(1).AddDays(-1);

        var rows = await db.Transactions.AsNoTracking()
            .Where(t => t.BookingDate >= from && t.BookingDate <= to)
            .Select(t => new SummaryRow(t.Kind, t.AppCategory, t.AmountCents, t.ExcludedFromTotals, t.Status))
            .ToListAsync(ct);

        var included = rows.Where(r => !r.ExcludedFromTotals).ToList();
        var excluded = rows.Where(r => r.ExcludedFromTotals).ToList();

        var incomeRows = included.Where(r => r.Kind == TransactionKind.Income).ToList();
        var expenseRows = included.Where(r => r.Kind == TransactionKind.Expense).ToList();

        // Somas em valor absoluto: o sentido já está em Kind, não no sinal.
        var incomeCents = incomeRows.Sum(r => Math.Abs(r.AmountCents));
        var expenseCents = expenseRows.Sum(r => Math.Abs(r.AmountCents));
        var excludedCents = excluded.Sum(r => Math.Abs(r.AmountCents));

        return new MonthlySummaryDto(
            Month: from.ToString("yyyy-MM"),
            From: from,
            To: to,
            Income: Money.FromCents(incomeCents),
            Expenses: Money.FromCents(expenseCents),
            Net: Money.FromCents(incomeCents - expenseCents),
            ExcludedTotal: Money.FromCents(excludedCents),
            PendingCount: rows.Count(r => r.Status == "PENDING"),
            ExpensesByCategory: BuildBreakdown(expenseRows, expenseCents),
            IncomeByCategory: BuildBreakdown(incomeRows, incomeCents));
    }

    public async Task<MonthlyTrendDto> GetMonthlyTrendAsync(DateOnly endMonthStart, int months = 6, CancellationToken ct = default)
    {
        var count = Math.Clamp(months, 1, 24);
        var lastMonth = new DateOnly(endMonthStart.Year, endMonthStart.Month, 1);
        var firstMonth = lastMonth.AddMonths(-(count - 1));
        var rangeEnd = lastMonth.AddMonths(1).AddDays(-1);

        var rows = await db.Transactions.AsNoTracking()
            .Where(t => !t.ExcludedFromTotals && t.BookingDate >= firstMonth && t.BookingDate <= rangeEnd)
            .Select(t => new { t.BookingDate, t.Kind, t.AmountCents })
            .ToListAsync(ct);

        var byMonth = rows
            .Where(r => r.BookingDate is not null)
            .GroupBy(r => new DateOnly(r.BookingDate!.Value.Year, r.BookingDate.Value.Month, 1))
            .ToDictionary(
                g => g.Key,
                g => (
                    Income: g.Where(r => r.Kind == TransactionKind.Income).Sum(r => Math.Abs(r.AmountCents)),
                    Expenses: g.Where(r => r.Kind == TransactionKind.Expense).Sum(r => Math.Abs(r.AmountCents))
                ));

        var points = new List<MonthlyTrendPointDto>(count);
        for (var i = 0; i < count; i++)
        {
            var m = firstMonth.AddMonths(i);
            var (incomeCents, expenseCents) = byMonth.TryGetValue(m, out var totals) ? totals : (0L, 0L);
            points.Add(new MonthlyTrendPointDto(
                Month: m.ToString("yyyy-MM"),
                Income: Money.FromCents(incomeCents),
                Expenses: Money.FromCents(expenseCents),
                Net: Money.FromCents(incomeCents - expenseCents)));
        }

        return new MonthlyTrendDto(points);
    }

    public async Task<SyncStatusDto> GetSyncStatusAsync(CancellationToken ct = default)
    {
        var items = await db.Items.AsNoTracking()
            .OrderBy(i => i.Id)
            .Select(i => new ItemStatusDto(
                i.Id,
                i.ConnectorName,
                i.Status,
                i.ConsentExpiresAt,
                i.ConsentExpired,
                i.LastErrorCode,
                i.LastSyncedAt))
            .ToListAsync(ct);

        return new SyncStatusDto(
            items.Select(i => i.LastSyncedAt).Max(),
            items.Any(i => i.ConsentExpired),
            items);
    }

    private static IQueryable<TransactionEntity> ApplyFilter(IQueryable<TransactionEntity> query, TransactionFilter filter)
    {
        if (filter.From is { } from)
        {
            query = query.Where(t => t.BookingDate >= from);
        }

        if (filter.To is { } to)
        {
            query = query.Where(t => t.BookingDate <= to);
        }

        if (!string.IsNullOrWhiteSpace(filter.AccountId))
        {
            query = query.Where(t => t.AccountId == filter.AccountId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            query = query.Where(t => t.AppCategory == filter.Category);
        }

        if (!string.IsNullOrWhiteSpace(filter.Kind))
        {
            query = query.Where(t => t.Kind == filter.Kind);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            query = query.Where(t => t.Description.Contains(filter.Search));
        }

        return query;
    }

    private static IReadOnlyList<CategoryTotalDto> BuildBreakdown(IReadOnlyList<SummaryRow> rows, long total) =>
        rows
            .GroupBy(r => r.AppCategory ?? "Sem categoria")
            .Select(g => new
            {
                Category = g.Key,
                Cents = g.Sum(r => Math.Abs(r.AmountCents)),
                Count = g.Count(),
            })
            .OrderByDescending(x => x.Cents)
            .Select(x => new CategoryTotalDto(
                x.Category,
                Money.FromCents(x.Cents),
                x.Count,
                total == 0 ? 0m : Math.Round(x.Cents * 100m / total, 1)))
            .ToList();
}
