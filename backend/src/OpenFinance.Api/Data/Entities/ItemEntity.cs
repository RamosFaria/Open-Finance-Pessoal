namespace OpenFinance.Api.Data.Entities;

public sealed class ItemEntity
{
    // ID da conexão na Pluggy (itemId).
    public required string Id { get; set; }
    public string? ConnectorName { get; set; }
    public string? Status { get; set; }
    public string? ExecutionStatus { get; set; }
    public DateTimeOffset? ConsentExpiresAt { get; set; }
    public bool ConsentExpired { get; set; }
    public string? LastErrorCode { get; set; }
    public DateTimeOffset? LastSyncedAt { get; set; }

    public List<AccountEntity> Accounts { get; set; } = [];
}
