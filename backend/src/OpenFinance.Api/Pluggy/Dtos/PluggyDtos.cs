namespace OpenFinance.Api.Pluggy.Dtos;

// Formas do JSON da Pluggy usadas pelo backend. Campos que não usamos são ignorados.
// Campos que podem vir nulos ficam anuláveis.

public sealed class PluggyAuthRequest
{
    public required string ClientId { get; init; }
    public required string ClientSecret { get; init; }
}

public sealed class PluggyAuthResponse
{
    public string? ApiKey { get; init; }
}

// O campo "code" da Pluggy é numérico (ex.: 401), por isso não o mapeamos como string.
public sealed class PluggyErrorResponse
{
    public string? CodeDescription { get; init; }
}

public sealed class PluggyPage<T>
{
    public int Page { get; init; } = 1;
    public int TotalPages { get; init; } = 1;
    public List<T> Results { get; init; } = [];
}

public sealed class PluggyItem
{
    public required string Id { get; init; }
    public string? Status { get; init; }
    public string? ExecutionStatus { get; init; }
    public DateTimeOffset? ConsentExpiresAt { get; init; }
    public PluggyConnector? Connector { get; init; }
    public PluggyItemError? Error { get; init; }
}

public sealed class PluggyConnector
{
    public string? Name { get; init; }
}

public sealed class PluggyItemError
{
    public string? Code { get; init; }
}

public sealed class PluggyAccount
{
    public required string Id { get; init; }
    public string? Type { get; init; }
    public string? Subtype { get; init; }
    public string? Number { get; init; }
    public string? Name { get; init; }
    public string? MarketingName { get; init; }
    public decimal? Balance { get; init; }
    public string? CurrencyCode { get; init; }
    public PluggyCreditData? CreditData { get; init; }
}

public sealed class PluggyCreditData
{
    public decimal? CreditLimit { get; init; }
    public decimal? AvailableCreditLimit { get; init; }
    public DateOnly? BalanceDueDate { get; init; }
}

// Envelope de paginação por cursor usado pelos endpoints v2 (ex.: GET /v2/transactions).
public sealed class PluggyCursorPage<T>
{
    public List<T> Results { get; init; } = [];
    public string? Next { get; init; }
}

public sealed class PluggyTransaction
{
    public required string Id { get; init; }
    public string? AccountId { get; init; }
    public DateTimeOffset Date { get; init; }
    public string? Description { get; init; }
    public string? DescriptionRaw { get; init; }
    public decimal Amount { get; init; }
    public string? CurrencyCode { get; init; }
    public decimal? Balance { get; init; }
    public string? Category { get; init; }
    public string? Status { get; init; }
    public string? Type { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
}
