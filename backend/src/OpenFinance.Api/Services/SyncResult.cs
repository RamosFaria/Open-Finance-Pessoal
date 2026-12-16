namespace OpenFinance.Api.Services;

public sealed record SyncResult(
    DateTimeOffset SyncedAt,
    bool HasExpiredConsent,
    IReadOnlyList<ItemSyncResult> Items);

public sealed record ItemSyncResult(
    string ItemId,
    string? ConnectorName,
    string? Status,
    DateTimeOffset? ConsentExpiresAt,
    bool ConsentExpired,
    bool EmptyRead,
    string? ConsentWarning,
    int AccountsSynced,
    int TransactionsAdded,
    int TransactionsUpdated,
    string? ErrorCode);
