using System.Globalization;
using OpenFinance.Api.Categorization;
using OpenFinance.Api.Services;

namespace OpenFinance.Api.Endpoints;

public static class FinanceEndpoints
{
    public static IEndpointRouteBuilder MapFinanceEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        // Saldo por conta, com total das contas bancárias e das faturas em aberto.
        api.MapGet("/accounts", async (FinanceQueryService query, CancellationToken ct) =>
            Results.Ok(await query.GetBalancesAsync(ct)));

        // Lista de transações, com filtros opcionais de período, categoria, conta, tipo e texto.
        api.MapGet("/transactions", async Task<IResult> (
            FinanceQueryService query,
            string? from,
            string? to,
            string? category,
            string? accountId,
            string? kind,
            string? q,
            int? limit,
            int? offset,
            CancellationToken ct) =>
        {
            if (!TryParseOptionalDate(from, out var fromDate))
            {
                return InvalidParameter("from", "use o formato yyyy-MM-dd.");
            }

            if (!TryParseOptionalDate(to, out var toDate))
            {
                return InvalidParameter("to", "use o formato yyyy-MM-dd.");
            }

            if (fromDate is not null && toDate is not null && fromDate > toDate)
            {
                return InvalidParameter("from", "'from' não pode ser depois de 'to'.");
            }

            if (kind is not null && kind is not (TransactionKind.Expense or TransactionKind.Income))
            {
                return InvalidParameter("kind", "use 'expense' ou 'income'.");
            }

            var filter = new TransactionFilter(
                From: fromDate,
                To: toDate,
                Category: category,
                AccountId: accountId,
                Kind: kind,
                Search: q,
                Limit: Math.Clamp(limit ?? 50, 1, 200),
                Offset: Math.Max(0, offset ?? 0));

            return Results.Ok(await query.GetTransactionsAsync(filter, ct));
        });

        // Resumo mensal: receitas, despesas, saldo do período e gastos por categoria.
        api.MapGet("/summary/monthly", async Task<IResult> (
            FinanceQueryService query,
            TimeProvider time,
            string? month,
            CancellationToken ct) =>
        {
            DateOnly monthStart;

            if (string.IsNullOrWhiteSpace(month))
            {
                var now = time.GetLocalNow();
                monthStart = new DateOnly(now.Year, now.Month, 1);
            }
            else if (!DateOnly.TryParseExact(
                         month + "-01",
                         "yyyy-MM-dd",
                         CultureInfo.InvariantCulture,
                         DateTimeStyles.None,
                         out monthStart))
            {
                return InvalidParameter("month", "use o formato yyyy-MM.");
            }

            return Results.Ok(await query.GetMonthlySummaryAsync(monthStart, ct));
        });

        // Evolução mensal (últimos N meses até o mês informado) para gráfico comparativo.
        api.MapGet("/summary/trend", async Task<IResult> (
            FinanceQueryService query,
            TimeProvider time,
            string? month,
            int? months,
            CancellationToken ct) =>
        {
            DateOnly monthStart;

            if (string.IsNullOrWhiteSpace(month))
            {
                var now = time.GetLocalNow();
                monthStart = new DateOnly(now.Year, now.Month, 1);
            }
            else if (!DateOnly.TryParseExact(
                         month + "-01",
                         "yyyy-MM-dd",
                         CultureInfo.InvariantCulture,
                         DateTimeStyles.None,
                         out monthStart))
            {
                return InvalidParameter("month", "use o formato yyyy-MM.");
            }

            return Results.Ok(await query.GetMonthlyTrendAsync(monthStart, months ?? 6, ct));
        });

        // Categorias configuradas em config/categories.json (para montar filtros no app).
        api.MapGet("/categories", async (ICategoryRulesProvider provider, CancellationToken ct) =>
        {
            var rules = await provider.GetAsync(ct);
            return Results.Ok(rules.Categories);
        });

        return app;
    }

    private static bool TryParseOptionalDate(string? value, out DateOnly? date)
    {
        date = null;

        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (!DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return false;
        }

        date = parsed;
        return true;
    }

    private static IResult InvalidParameter(string parameter, string message) =>
        Results.BadRequest(new { error = "invalid_parameter", parameter, message });
}
