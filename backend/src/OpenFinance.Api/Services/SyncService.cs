using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OpenFinance.Api.Categorization;
using OpenFinance.Api.Data;
using OpenFinance.Api.Data.Entities;
using OpenFinance.Api.Pluggy;
using OpenFinance.Api.Providers;

namespace OpenFinance.Api.Services;

public sealed class SyncService(
    IBankDataProvider provider,
    OpenFinanceDbContext db,
    ICategoryRulesProvider rulesProvider,
    TimeProvider timeProvider,
    ILogger<SyncService> logger)
{
    private const string ExpiredConsentHint =
        "Renove a autorização no Passport/Meu Pluggy ou, no fluxo do Dashboard, em Demo -> Connect Account -> MeuPluggy. Confira o itemId depois de renovar: ele pode mudar. Veja docs/consentimento.md.";

    public async Task<SyncResult> SyncAllAsync(CancellationToken ct = default)
    {
        var now = timeProvider.GetUtcNow();
        var rules = await rulesProvider.GetAsync(ct);
        var results = new List<ItemSyncResult>();

        var itemIds = provider.GetConfiguredItemIds();

        foreach (var itemId in itemIds)
        {
            results.Add(await SyncItemAsync(itemId, now, rules, ct));
        }

        return new SyncResult(
            SyncedAt: now,
            HasExpiredConsent: results.Any(r => r.ConsentExpired),
            Items: results);
    }

    private async Task<ItemSyncResult> SyncItemAsync(
        string itemId,
        DateTimeOffset now,
        CategoryRules rules,
        CancellationToken ct)
    {
        try
        {
            var bankItem = await provider.GetItemAsync(itemId, ct);
            var bankAccounts = await provider.GetAccountsAsync(itemId, ct);

            var explicitExpired = IsExplicitlyExpired(bankItem, now);
            var emptyAccounts = bankAccounts.Count == 0;
            var consentExpired = explicitExpired || emptyAccounts;

            var itemEntity = await db.Items.FindAsync([itemId], ct);
            if (itemEntity is null)
            {
                itemEntity = new ItemEntity { Id = itemId };
                db.Items.Add(itemEntity);
            }

            itemEntity.ConnectorName = bankItem.ConnectorName;
            itemEntity.Status = bankItem.Status;
            itemEntity.ExecutionStatus = bankItem.ExecutionStatus;
            itemEntity.ConsentExpiresAt = bankItem.ConsentExpiresAt;
            itemEntity.ConsentExpired = consentExpired;
            itemEntity.LastErrorCode = bankItem.ErrorCode;
            itemEntity.LastSyncedAt = now;

            var totalAdded = 0;
            var totalUpdated = 0;
            var totalTransactionsFetched = 0;

            foreach (var bankAccount in bankAccounts)
            {
                await UpsertAccountAsync(itemId, bankAccount, now, ct);

                var bankTransactions = await provider.GetTransactionsAsync(bankAccount.Id, ct);
                totalTransactionsFetched += bankTransactions.Count;

                var (added, updated) = await UpsertTransactionsAsync(
                    bankAccount.Id,
                    bankAccount.Type,
                    bankTransactions,
                    rules,
                    now,
                    ct);

                totalAdded += added;
                totalUpdated += updated;
            }

            await db.SaveChangesAsync(ct);

            var emptyRead = emptyAccounts || totalTransactionsFetched == 0;
            var warning = BuildConsentWarning(bankItem, explicitExpired, emptyAccounts, emptyRead, now);

            logger.LogInformation(
                "Sincronizacao ({Provider}) concluida para item {ItemId}: {Accounts} conta(s), {Added} transacao(oes) nova(s), {Updated} atualizada(s), consentExpired={ConsentExpired}.",
                provider.Name,
                itemId,
                bankAccounts.Count,
                totalAdded,
                totalUpdated,
                consentExpired);

            return new ItemSyncResult(
                ItemId: itemId,
                ConnectorName: bankItem.ConnectorName,
                Status: bankItem.Status,
                ConsentExpiresAt: bankItem.ConsentExpiresAt,
                ConsentExpired: consentExpired,
                EmptyRead: emptyRead,
                ConsentWarning: warning,
                AccountsSynced: bankAccounts.Count,
                TransactionsAdded: totalAdded,
                TransactionsUpdated: totalUpdated,
                ErrorCode: bankItem.ErrorCode);
        }
        catch (PluggyException ex)
        {
            logger.LogWarning(
                "Falha ao sincronizar item {ItemId}: {Operation}, status {StatusCode}, codigo {Code}",
                itemId,
                ex.Operation,
                ex.StatusCode,
                ex.CodeDescription);

            var code = ex.CodeDescription ?? $"HTTP_{ex.StatusCode}";
            await RecordErrorAsync(itemId, code, ct);
            return Failed(itemId, code);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning("Falha de rede ao sincronizar item {ItemId}: {Message}", itemId, ex.Message);
            await RecordErrorAsync(itemId, "NETWORK_ERROR", ct);
            return Failed(itemId, "NETWORK_ERROR");
        }
        catch (JsonException ex)
        {
            logger.LogWarning("Resposta inesperada do provedor ao sincronizar item {ItemId}: {Type}", itemId, ex.GetType().Name);
            await RecordErrorAsync(itemId, "INVALID_RESPONSE", ct);
            return Failed(itemId, "INVALID_RESPONSE");
        }
    }

    private async Task UpsertAccountAsync(string itemId, BankAccount source, DateTimeOffset now, CancellationToken ct)
    {
        var entity = await db.Accounts.FindAsync([source.Id], ct);
        if (entity is null)
        {
            entity = new AccountEntity { Id = source.Id, ItemId = itemId };
            db.Accounts.Add(entity);
        }

        entity.ItemId = itemId;
        entity.Type = source.Type;
        entity.Subtype = source.Subtype;
        entity.Name = source.Name;
        entity.MarketingName = source.MarketingName;
        entity.MaskedNumber = Masking.MaskNumber(source.Number);
        entity.CurrencyCode = source.CurrencyCode;
        entity.BalanceCents = Money.ToCents(source.Balance);
        entity.CreditLimitCents = Money.ToCents(source.CreditLimit);
        entity.AvailableCreditLimitCents = Money.ToCents(source.AvailableCreditLimit);
        entity.BalanceDueDate = source.BalanceDueDate;
        entity.UpdatedAt = now;
    }

    private async Task<(int Added, int Updated)> UpsertTransactionsAsync(
        string accountId,
        string? accountType,
        List<BankTransaction> source,
        CategoryRules rules,
        DateTimeOffset now,
        CancellationToken ct)
    {
        if (source.Count == 0)
        {
            return (0, 0);
        }

        // Deduplica por ID caso a paginação traga o mesmo registro em duas páginas.
        var unique = source
            .Where(t => !string.IsNullOrWhiteSpace(t.Id))
            .GroupBy(t => t.Id)
            .Select(g => g.Last())
            .ToList();

        // Carrega registros já existentes em lotes para respeitar o limite de parâmetros do SQLite.
        var existing = new Dictionary<string, TransactionEntity>(StringComparer.Ordinal);
        foreach (var batch in unique.Select(t => t.Id).Chunk(400))
        {
            var found = await db.Transactions
                .Where(t => batch.Contains(t.Id))
                .ToListAsync(ct);

            foreach (var tx in found)
            {
                existing[tx.Id] = tx;
            }
        }

        var added = 0;
        var updated = 0;

        foreach (var tx in unique)
        {
            if (!existing.TryGetValue(tx.Id, out var entity))
            {
                entity = new TransactionEntity
                {
                    Id = tx.Id,
                    AccountId = accountId,
                };
                db.Transactions.Add(entity);
                added++;
            }
            else
            {
                updated++;
            }

            var description = tx.Description ?? string.Empty;
            var categorization = rules.Categorize(description, tx.Category);
            var utcDate = tx.Date.ToUniversalTime();

            entity.AccountId = accountId;
            entity.Date = utcDate;
            entity.BookingDate = DateOnly.FromDateTime(utcDate.UtcDateTime);
            entity.Description = description;
            entity.AmountCents = Money.ToCents(tx.Amount);
            entity.CurrencyCode = tx.CurrencyCode ?? "BRL";
            entity.Status = tx.Status;
            entity.Type = tx.Type;
            entity.Category = tx.Category;
            entity.AppCategory = categorization.Category;
            entity.ExcludedFromTotals = categorization.ExcludeFromTotals;
            entity.Kind = TransactionKind.From(accountType, tx.Amount);
            entity.BalanceCents = Money.ToCents(tx.Balance);
            entity.UpdatedAtPluggy = tx.UpdatedAt;
            entity.SyncedAt = now;
        }

        return (added, updated);
    }

    // Grava o último erro do item, mesmo que ele ainda não exista no banco (falha na primeira sincronização).
    private async Task RecordErrorAsync(string itemId, string errorCode, CancellationToken ct)
    {
        var item = await db.Items.FindAsync([itemId], ct);
        if (item is null)
        {
            item = new ItemEntity { Id = itemId };
            db.Items.Add(item);
        }

        item.LastErrorCode = errorCode;
        await db.SaveChangesAsync(ct);
    }

    internal static bool IsExplicitlyExpired(BankItem item, DateTimeOffset now) =>
        string.Equals(item.Status, "LOGIN_ERROR", StringComparison.OrdinalIgnoreCase)
        || string.Equals(item.ExecutionStatus, "USER_AUTHORIZATION_EXPIRED", StringComparison.OrdinalIgnoreCase)
        || string.Equals(item.ErrorCode, "USER_AUTHORIZATION_EXPIRED", StringComparison.OrdinalIgnoreCase)
        || (item.ConsentExpiresAt is not null && item.ConsentExpiresAt.Value <= now);

    private static string? BuildConsentWarning(
        BankItem item,
        bool explicitExpired,
        bool emptyAccounts,
        bool emptyRead,
        DateTimeOffset now)
    {
        if (explicitExpired)
        {
            return $"Consentimento expirado (status={item.Status ?? "desconhecido"}, code={item.ErrorCode ?? "EXPIRED"}). {ExpiredConsentHint}";
        }

        if (emptyAccounts)
        {
            return $"Nenhuma conta retornada pelo provedor. Leituras vazias costumam indicar consentimento expirado. {ExpiredConsentHint}";
        }

        if (emptyRead)
        {
            return $"Nenhuma transação retornada para as contas deste item. Se a conta tem movimentação, verifique se o consentimento do MeuPluggy expirou. {ExpiredConsentHint}";
        }

        if (item.ConsentExpiresAt is not null && item.ConsentExpiresAt.Value <= now.AddDays(30))
        {
            return $"Atenção: consentimento expira em {item.ConsentExpiresAt.Value:yyyy-MM-dd}. {ExpiredConsentHint}";
        }

        return null;
    }

    private static ItemSyncResult Failed(string itemId, string errorCode) => new(
        ItemId: itemId,
        ConnectorName: null,
        Status: null,
        ConsentExpiresAt: null,
        ConsentExpired: false,
        EmptyRead: true,
        ConsentWarning: null,
        AccountsSynced: 0,
        TransactionsAdded: 0,
        TransactionsUpdated: 0,
        ErrorCode: errorCode);
}
