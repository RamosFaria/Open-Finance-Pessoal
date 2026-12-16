namespace OpenFinance.Api.Providers;

// Abstração somente leitura para obter contas, saldos e transações de um provedor bancário.
public interface IBankDataProvider
{
    string Name { get; }

    IReadOnlyList<string> GetConfiguredItemIds();

    Task<BankItem> GetItemAsync(string itemId, CancellationToken ct = default);

    Task<List<BankAccount>> GetAccountsAsync(string itemId, CancellationToken ct = default);

    Task<List<BankTransaction>> GetTransactionsAsync(string accountId, CancellationToken ct = default);
}
