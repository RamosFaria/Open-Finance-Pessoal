namespace OpenFinance.Api.Providers;

// Modelos independentes do provedor (Pluggy ou Fake) usados pela sincronização.

public sealed record BankItem(
    string Id,
    string? ConnectorName,
    string? Status,
    string? ExecutionStatus,
    DateTimeOffset? ConsentExpiresAt,
    string? ErrorCode);

public sealed record BankAccount(
    string Id,
    string? Type,
    string? Subtype,
    string? Name,
    string? MarketingName,
    string? Number,
    string? CurrencyCode,
    decimal? Balance,
    decimal? CreditLimit,
    decimal? AvailableCreditLimit,
    DateOnly? BalanceDueDate);

public sealed record BankTransaction(
    string Id,
    string AccountId,
    DateTimeOffset Date,
    string? Description,
    decimal Amount,
    string? CurrencyCode,
    string? Status,
    string? Type,
    string? Category,
    decimal? Balance,
    DateTimeOffset? UpdatedAt);
