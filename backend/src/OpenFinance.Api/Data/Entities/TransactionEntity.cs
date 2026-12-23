namespace OpenFinance.Api.Data.Entities;

public sealed class TransactionEntity
{
    // UUID da transação na Pluggy. Usado como chave primária para impedir duplicação.
    public required string Id { get; set; }
    public required string AccountId { get; set; }

    // Data original da Pluggy (UTC).
    public DateTimeOffset Date { get; set; }

    // Dia do lançamento no calendário (a partir da data UTC). Usado em filtros de período.
    public DateOnly? BookingDate { get; set; }

    public string Description { get; set; } = "";
    public long AmountCents { get; set; }
    public string CurrencyCode { get; set; } = "BRL";
    public string? Status { get; set; }
    public string? Type { get; set; }

    // Categoria enviada pela Pluggy. Pode vir vazia.
    public string? Category { get; set; }

    // Categoria definida pelas regras do backend (config/categories.json).
    public string? AppCategory { get; set; }

    // "expense" ou "income", pelo tipo da conta e pelo sinal do valor.
    public string? Kind { get; set; }

    // Transferências e pagamentos de fatura: não entram nos somatórios de receita e despesa.
    public bool ExcludedFromTotals { get; set; }

    public long? BalanceCents { get; set; }
    public DateTimeOffset? UpdatedAtPluggy { get; set; }
    public DateTimeOffset SyncedAt { get; set; }

    public AccountEntity Account { get; set; } = null!;
}
