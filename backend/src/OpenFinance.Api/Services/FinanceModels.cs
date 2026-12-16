namespace OpenFinance.Api.Services;

// Respostas da API final. Valores monetários são decimal (reais), não centavos.

public sealed record AccountBalanceDto(
    string Id,
    string ItemId,
    string? ConnectorName,
    string? Type,
    string? Subtype,
    string? Name,
    string? MaskedNumber,
    string? CurrencyCode,
    decimal? Balance,
    decimal? CreditLimit,
    decimal? AvailableCreditLimit,
    DateOnly? BalanceDueDate,
    DateTimeOffset UpdatedAt);

public sealed record BalancesDto(
    DateTimeOffset? AsOf,
    IReadOnlyList<AccountBalanceDto> Accounts,
    // Soma dos saldos das contas bancárias.
    decimal BankBalanceTotal,
    // Soma das faturas em aberto dos cartões.
    decimal CreditOpenInvoiceTotal);

public sealed record TransactionDto(
    string Id,
    string AccountId,
    DateOnly? BookingDate,
    DateTimeOffset Date,
    string Description,
    decimal Amount,
    string? CurrencyCode,
    string? Kind,
    string? Category,
    string? PluggyCategory,
    string? Status,
    bool ExcludedFromTotals,
    string? AccountName = null,
    string? AccountType = null);

public sealed record TransactionPageDto(
    int Total,
    int Limit,
    int Offset,
    IReadOnlyList<TransactionDto> Items);

public sealed record TransactionFilter(
    DateOnly? From,
    DateOnly? To,
    string? Category,
    string? AccountId,
    string? Kind,
    string? Search,
    int Limit,
    int Offset);

public sealed record CategoryTotalDto(
    string Category,
    decimal Total,
    int Count,
    decimal SharePercent);

public sealed record MonthlySummaryDto(
    string Month,
    DateOnly From,
    DateOnly To,
    decimal Income,
    decimal Expenses,
    decimal Net,
    // Transferências e pagamentos de fatura: não entram em receita nem em despesa.
    decimal ExcludedTotal,
    int PendingCount,
    IReadOnlyList<CategoryTotalDto> ExpensesByCategory,
    IReadOnlyList<CategoryTotalDto> IncomeByCategory);

public sealed record MonthlyTrendPointDto(
    string Month,
    decimal Income,
    decimal Expenses,
    decimal Net);

public sealed record MonthlyTrendDto(
    IReadOnlyList<MonthlyTrendPointDto> Months);

public sealed record ItemStatusDto(
    string Id,
    string? ConnectorName,
    string? Status,
    DateTimeOffset? ConsentExpiresAt,
    bool ConsentExpired,
    string? LastErrorCode,
    DateTimeOffset? LastSyncedAt);

public sealed record SyncStatusDto(
    DateTimeOffset? LastSyncedAt,
    bool AnyConsentExpired,
    IReadOnlyList<ItemStatusDto> Items);

// Linhas projetadas do banco (usadas só internamente pelo serviço de consulta).
internal sealed record AccountRow(
    string Id,
    string ItemId,
    string? ConnectorName,
    string? Type,
    string? Subtype,
    string? Name,
    string? MaskedNumber,
    string? CurrencyCode,
    long? BalanceCents,
    long? CreditLimitCents,
    long? AvailableCreditLimitCents,
    DateOnly? BalanceDueDate,
    DateTimeOffset UpdatedAt);

internal sealed record TransactionRow(
    string Id,
    string AccountId,
    DateOnly? BookingDate,
    DateTimeOffset Date,
    string Description,
    long AmountCents,
    string? CurrencyCode,
    string? Kind,
    string? AppCategory,
    string? PluggyCategory,
    string? Status,
    bool ExcludedFromTotals,
    string? AccountName,
    string? AccountType);

internal sealed record SummaryRow(
    string? Kind,
    string? AppCategory,
    long AmountCents,
    bool ExcludedFromTotals,
    string? Status);
