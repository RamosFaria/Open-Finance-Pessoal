using OpenFinance.Api.Services;

namespace OpenFinance.Api.Endpoints;

public static class SyncEndpoints
{
    public static IEndpointRouteBuilder MapSyncEndpoints(this IEndpointRouteBuilder app)
    {
        // Dispara a sincronização de contas e transações de todos os itens configurados.
        app.MapPost("/api/sync", async (SyncService sync, CancellationToken ct) =>
            Results.Ok(await sync.SyncAllAsync(ct)));

        // Situação da última sincronização e do consentimento de cada item.
        app.MapGet("/api/sync/status", async (FinanceQueryService query, CancellationToken ct) =>
            Results.Ok(await query.GetSyncStatusAsync(ct)));

        return app;
    }
}
