namespace OpenFinance.Api.Categorization;

// Despesa ou receita, pelo tipo da conta e pelo sinal do valor (como a Pluggy envia).
// Conta bancária: valor negativo é saída (despesa). Cartão: valor positivo é compra (despesa).
// Valores do sentido contrário (pagamento de fatura, estorno) entram como receita, a menos que uma regra os exclua.
public static class TransactionKind
{
    public const string Expense = "expense";
    public const string Income = "income";

    public static string From(string? accountType, decimal amount) =>
        accountType == "CREDIT"
            ? (amount > 0 ? Expense : Income)
            : (amount < 0 ? Expense : Income);
}
