using System.Net.Http.Json;
using OpenFinance.Api.Pluggy.Dtos;

namespace OpenFinance.Api.Pluggy;

// Leituras da Pluggy. O X-API-KEY é adicionado pelo PluggyAuthHandler.
public sealed class PluggyClient(HttpClient http)
{
    public async Task<PluggyItem> GetItemAsync(string itemId, CancellationToken ct = default)
    {
        const string operation = "GET /items/{id}";
        using var response = await http.GetAsync($"items/{Uri.EscapeDataString(itemId)}", ct);
        if (!response.IsSuccessStatusCode)
        {
            throw await PluggyException.FromResponseAsync(response, operation, ct);
        }

        return await response.Content.ReadFromJsonAsync<PluggyItem>(PluggyJson.Options, ct)
            ?? throw new InvalidOperationException($"Resposta vazia da Pluggy em {operation}.");
    }

    // Lista as contas de um item, percorrendo as páginas até o fim.
    public async Task<List<PluggyAccount>> GetAccountsAsync(string itemId, CancellationToken ct = default)
    {
        const string operation = "GET /accounts";
        var accounts = new List<PluggyAccount>();
        var page = 1;
        int totalPages;

        do
        {
            var url = $"accounts?itemId={Uri.EscapeDataString(itemId)}&page={page}";
            using var response = await http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                throw await PluggyException.FromResponseAsync(response, operation, ct);
            }

            var body = await response.Content.ReadFromJsonAsync<PluggyPage<PluggyAccount>>(PluggyJson.Options, ct)
                ?? throw new InvalidOperationException($"Resposta vazia da Pluggy em {operation}.");

            accounts.AddRange(body.Results);
            totalPages = body.TotalPages;
            page++;

            if (body.Results.Count == 0)
            {
                break;
            }
        }
        while (page <= totalPages);

        return accounts;
    }

    // Lista todas as transações de uma conta usando GET /v2/transactions (paginação por cursor).
    // O campo "next" já vem pronto como query string e deve ser anexado exatamente como recebido.
    public async Task<List<PluggyTransaction>> GetTransactionsAsync(
        string accountId,
        DateTimeOffset? createdAtFrom = null,
        CancellationToken ct = default)
    {
        const string operation = "GET /v2/transactions";
        var transactions = new List<PluggyTransaction>();

        var nextQuery = $"?accountId={Uri.EscapeDataString(accountId)}";
        if (createdAtFrom is not null)
        {
            var iso = createdAtFrom.Value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");
            nextQuery += $"&createdAtFrom={Uri.EscapeDataString(iso)}";
        }

        string? previousQuery = null;
        while (!string.IsNullOrWhiteSpace(nextQuery) && nextQuery != previousQuery)
        {
            previousQuery = nextQuery;
            var url = nextQuery.StartsWith('?')
                ? $"v2/transactions{nextQuery}"
                : $"v2/transactions?{nextQuery}";

            using var response = await http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                throw await PluggyException.FromResponseAsync(response, operation, ct);
            }

            var body = await response.Content.ReadFromJsonAsync<PluggyCursorPage<PluggyTransaction>>(PluggyJson.Options, ct)
                ?? throw new InvalidOperationException($"Resposta vazia da Pluggy em {operation}.");

            transactions.AddRange(body.Results);
            nextQuery = body.Next;
        }

        return transactions;
    }
}
