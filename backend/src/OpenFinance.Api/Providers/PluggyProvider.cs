using Microsoft.Extensions.Options;
using OpenFinance.Api.Configuration;
using OpenFinance.Api.Pluggy;

namespace OpenFinance.Api.Providers;

// Implementação real de IBankDataProvider usando a API da Pluggy.
public sealed class PluggyProvider(PluggyClient client, IOptions<PluggyOptions> options) : IBankDataProvider
{
    public string Name => "Pluggy";

    public IReadOnlyList<string> GetConfiguredItemIds() =>
        options.Value.ItemIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

    public async Task<BankItem> GetItemAsync(string itemId, CancellationToken ct = default)
    {
        var item = await client.GetItemAsync(itemId, ct);
        return new BankItem(
            Id: item.Id,
            ConnectorName: item.Connector?.Name,
            Status: item.Status,
            ExecutionStatus: item.ExecutionStatus,
            ConsentExpiresAt: item.ConsentExpiresAt,
            ErrorCode: item.Error?.Code);
    }

    public async Task<List<BankAccount>> GetAccountsAsync(string itemId, CancellationToken ct = default)
    {
        var accounts = await client.GetAccountsAsync(itemId, ct);
        return accounts.Select(a => new BankAccount(
            Id: a.Id,
            Type: a.Type,
            Subtype: a.Subtype,
            Name: a.Name,
            MarketingName: a.MarketingName,
            Number: a.Number,
            CurrencyCode: a.CurrencyCode,
            Balance: a.Balance,
            CreditLimit: a.CreditData?.CreditLimit,
            AvailableCreditLimit: a.CreditData?.AvailableCreditLimit,
            BalanceDueDate: a.CreditData?.BalanceDueDate)).ToList();
    }

    public async Task<List<BankTransaction>> GetTransactionsAsync(string accountId, CancellationToken ct = default)
    {
        var transactions = await client.GetTransactionsAsync(accountId, ct: ct);
        return transactions.Select(t => new BankTransaction(
            Id: t.Id,
            AccountId: t.AccountId ?? accountId,
            Date: t.Date,
            Description: t.Description ?? t.DescriptionRaw,
            Amount: t.Amount,
            CurrencyCode: t.CurrencyCode,
            Status: t.Status,
            Type: t.Type,
            Category: t.Category,
            Balance: t.Balance,
            UpdatedAt: t.UpdatedAt)).ToList();
    }
}
