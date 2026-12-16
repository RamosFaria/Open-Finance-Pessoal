using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OpenFinance.Api.Configuration;
using OpenFinance.Api.Pluggy;
using OpenFinance.Api.Providers;
using OpenFinance.Api.Services;
using OpenFinance.Api.Tests.Helpers;

namespace OpenFinance.Api.Tests;

public class SyncServiceTests
{
    [Fact]
    public async Task SyncAll_PaginatesV2Transactions_CategorizesAndDoesNotDuplicateOnSecondRun()
    {
        var (conn, db) = TestDb.Create();
        using var _ = conn;
        await using var __ = db;

        var txStatus = "PENDING";
        var pluggyHandler = new ScriptedHandler(req => req.RequestUri!.PathAndQuery switch
        {
            "/items/item-1" => Http.Json(HttpStatusCode.OK,
                "{\"id\":\"item-1\",\"status\":\"UPDATED\",\"executionStatus\":\"SUCCESS\"," +
                "\"consentExpiresAt\":\"2027-12-01T00:00:00Z\",\"connector\":{\"name\":\"MeuPluggy\"}}"),
            "/accounts?itemId=item-1&page=1" => Http.Json(HttpStatusCode.OK,
                "{\"total\":1,\"totalPages\":1,\"page\":1,\"results\":[{" +
                "\"id\":\"acc-1\",\"type\":\"BANK\",\"subtype\":\"CHECKING_ACCOUNT\"," +
                "\"number\":\"0001/12345-6\",\"name\":\"Conta Corrente\",\"currencyCode\":\"BRL\",\"balance\":1500.75}]}"),
            "/v2/transactions?accountId=acc-1" => Http.Json(HttpStatusCode.OK,
                "{\"results\":[{\"id\":\"tx-1\",\"accountId\":\"acc-1\",\"date\":\"2026-12-01T00:00:00Z\"," +
                $"\"description\":\"Padaria\",\"amount\":-25.50,\"currencyCode\":\"BRL\",\"status\":\"{txStatus}\",\"type\":\"DEBIT\"}}]," +
                "\"next\":\"?accountId=acc-1&after=cursor-2\"}"),
            "/v2/transactions?accountId=acc-1&after=cursor-2" => Http.Json(HttpStatusCode.OK,
                "{\"results\":[{\"id\":\"tx-2\",\"accountId\":\"acc-1\",\"date\":\"2026-12-02T00:00:00Z\"," +
                "\"description\":\"Salario\",\"amount\":5000.00,\"currencyCode\":\"BRL\",\"status\":\"POSTED\",\"type\":\"CREDIT\"}]," +
                "\"next\":null}"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });

        var provider = new PluggyProvider(
            new PluggyClient(Http.Client(pluggyHandler)),
            Options.Create(new PluggyOptions { ClientId = "id", ClientSecret = "secret", ItemIds = ["item-1"] }));

        var service = new SyncService(
            provider,
            db,
            new StaticRulesProvider(TestRules.Rules),
            new FakeTime(DateTimeOffset.Parse("2026-12-11T12:00:00Z")),
            NullLogger<SyncService>.Instance);

        var first = await service.SyncAllAsync();

        Assert.False(first.HasExpiredConsent);
        var firstItem = Assert.Single(first.Items);
        Assert.Equal(1, firstItem.AccountsSynced);
        Assert.Equal(2, firstItem.TransactionsAdded);
        Assert.Equal(0, firstItem.TransactionsUpdated);
        Assert.False(firstItem.ConsentExpired);
        Assert.False(firstItem.EmptyRead);

        // Segunda sincronização: tx-1 mudou de PENDING para POSTED; não pode duplicar.
        txStatus = "POSTED";
        var second = await service.SyncAllAsync();

        var secondItem = Assert.Single(second.Items);
        Assert.Equal(0, secondItem.TransactionsAdded);
        Assert.Equal(2, secondItem.TransactionsUpdated);

        Assert.Equal(1, await db.Items.CountAsync());
        Assert.Equal(1, await db.Accounts.CountAsync());
        Assert.Equal(2, await db.Transactions.CountAsync());

        var tx1 = await db.Transactions.FindAsync("tx-1");
        Assert.NotNull(tx1);
        Assert.Equal(-2550, tx1!.AmountCents);
        Assert.Equal("POSTED", tx1.Status);
        Assert.Equal("Alimentação", tx1.AppCategory);
        Assert.Equal("expense", tx1.Kind);
        Assert.False(tx1.ExcludedFromTotals);
        Assert.Equal(new DateOnly(2026, 12, 1), tx1.BookingDate);

        var tx2 = await db.Transactions.FindAsync("tx-2");
        Assert.Equal("Outros", tx2!.AppCategory);
        Assert.Equal("income", tx2.Kind);
    }

    [Fact]
    public async Task SyncAll_FlagsExpiredConsent_WhenReadsComeBackEmpty()
    {
        var (conn, db) = TestDb.Create();
        using var _ = conn;
        await using var __ = db;

        var pluggyHandler = new ScriptedHandler(req => req.RequestUri!.PathAndQuery switch
        {
            "/items/item-empty" => Http.Json(HttpStatusCode.OK,
                "{\"id\":\"item-empty\",\"status\":\"UPDATED\",\"executionStatus\":\"SUCCESS\"," +
                "\"connector\":{\"name\":\"MeuPluggy\"}}"),
            "/accounts?itemId=item-empty&page=1" => Http.Json(HttpStatusCode.OK,
                "{\"total\":0,\"totalPages\":1,\"page\":1,\"results\":[]}"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });

        var provider = new PluggyProvider(
            new PluggyClient(Http.Client(pluggyHandler)),
            Options.Create(new PluggyOptions { ClientId = "id", ClientSecret = "secret", ItemIds = ["item-empty"] }));

        var service = new SyncService(
            provider,
            db,
            new StaticRulesProvider(TestRules.Rules),
            new FakeTime(DateTimeOffset.Parse("2026-12-11T12:00:00Z")),
            NullLogger<SyncService>.Instance);

        var result = await service.SyncAllAsync();

        Assert.True(result.HasExpiredConsent);
        var item = Assert.Single(result.Items);
        Assert.True(item.ConsentExpired);
        Assert.True(item.EmptyRead);
        Assert.NotNull(item.ConsentWarning);
        Assert.Contains("consentimento expirado", item.ConsentWarning, StringComparison.OrdinalIgnoreCase);

        var storedItem = await db.Items.FindAsync("item-empty");
        Assert.True(storedItem!.ConsentExpired);
    }

    [Fact]
    public async Task SyncAll_FlagsExpiredConsent_WhenPluggyReportsUserAuthorizationExpired()
    {
        var (conn, db) = TestDb.Create();
        using var _ = conn;
        await using var __ = db;

        var pluggyHandler = new ScriptedHandler(req => req.RequestUri!.PathAndQuery switch
        {
            "/items/item-exp" => Http.Json(HttpStatusCode.OK,
                "{\"id\":\"item-exp\",\"status\":\"LOGIN_ERROR\",\"executionStatus\":\"USER_AUTHORIZATION_EXPIRED\"," +
                "\"consentExpiresAt\":\"2026-12-01T00:00:00Z\",\"error\":{\"code\":\"USER_AUTHORIZATION_EXPIRED\"}," +
                "\"connector\":{\"name\":\"MeuPluggy\"}}"),
            "/accounts?itemId=item-exp&page=1" => Http.Json(HttpStatusCode.OK,
                "{\"total\":0,\"totalPages\":1,\"page\":1,\"results\":[]}"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });

        var provider = new PluggyProvider(
            new PluggyClient(Http.Client(pluggyHandler)),
            Options.Create(new PluggyOptions { ClientId = "id", ClientSecret = "secret", ItemIds = ["item-exp"] }));

        var service = new SyncService(
            provider,
            db,
            new StaticRulesProvider(TestRules.Rules),
            new FakeTime(DateTimeOffset.Parse("2026-12-11T12:00:00Z")),
            NullLogger<SyncService>.Instance);

        var result = await service.SyncAllAsync();

        Assert.True(result.HasExpiredConsent);
        var item = Assert.Single(result.Items);
        Assert.True(item.ConsentExpired);
        Assert.Equal("USER_AUTHORIZATION_EXPIRED", item.ErrorCode);
        Assert.NotNull(item.ConsentWarning);
    }
}
