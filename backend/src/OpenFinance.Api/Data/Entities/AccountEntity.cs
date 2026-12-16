namespace OpenFinance.Api.Data.Entities;

public sealed class AccountEntity
{
    // UUID da conta na Pluggy.
    public required string Id { get; set; }
    public required string ItemId { get; set; }
    public string? Type { get; set; }
    public string? Subtype { get; set; }
    public string? Name { get; set; }
    public string? MarketingName { get; set; }
    public string? MaskedNumber { get; set; }
    public string? CurrencyCode { get; set; }

    // Conta: saldo disponível em centavos. Cartão: fatura em aberto em centavos.
    public long? BalanceCents { get; set; }
    public long? CreditLimitCents { get; set; }
    public long? AvailableCreditLimitCents { get; set; }
    public DateOnly? BalanceDueDate { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ItemEntity Item { get; set; } = null!;
    public List<TransactionEntity> Transactions { get; set; } = [];
}
