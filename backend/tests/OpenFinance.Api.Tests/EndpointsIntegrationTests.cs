using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using OpenFinance.Api.Categorization;
using OpenFinance.Api.Services;

namespace OpenFinance.Api.Tests;

// Testes de integração HTTP dos endpoints principais rodando em modo Fake com SQLite temporário.
public sealed class EndpointsIntegrationTests : IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"openfinance-it-{Guid.NewGuid():N}.db");
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("DataProvider", "Fake");
                builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
            });

        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        TryDelete(_dbPath);
        TryDelete(_dbPath + "-shm");
        TryDelete(_dbPath + "-wal");
    }

    [Fact]
    public async Task Health_ReturnsOkAndFakeProvider()
    {
        var response = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"ok\"", body);
        Assert.Contains("\"provider\":\"Fake\"", body);
    }

    [Fact]
    public async Task Accounts_ReturnsDemoAccountsAndTotals()
    {
        var balances = await _client.GetFromJsonAsync<BalancesDto>("/api/accounts");

        Assert.NotNull(balances);
        Assert.Equal(3, balances!.Accounts.Count);
        Assert.True(balances.BankBalanceTotal > 0);
        Assert.True(balances.CreditOpenInvoiceTotal > 0);
    }

    [Fact]
    public async Task Categories_ReturnsConfiguredRules()
    {
        var categories = await _client.GetFromJsonAsync<List<CategoryInfo>>("/api/categories");

        Assert.NotNull(categories);
        Assert.Contains(categories!, c => c.Name == "Alimentação" && !c.ExcludeFromTotals);
        Assert.Contains(categories!, c => c.Name == "Transferências" && c.ExcludeFromTotals);
    }

    [Fact]
    public async Task Transactions_SupportsFiltersAndRejectsInvalidParameters()
    {
        var page = await _client.GetFromJsonAsync<TransactionPageDto>("/api/transactions?category=Alimenta%C3%A7%C3%A3o&kind=expense&limit=10");

        Assert.NotNull(page);
        Assert.True(page!.Total > 0);
        Assert.All(page.Items, t =>
        {
            Assert.Equal("Alimentação", t.Category);
            Assert.Equal("expense", t.Kind);
        });

        var invalidKind = await _client.GetAsync("/api/transactions?kind=invalid");
        Assert.Equal(HttpStatusCode.BadRequest, invalidKind.StatusCode);

        var invalidDate = await _client.GetAsync("/api/transactions?from=2026-99-99");
        Assert.Equal(HttpStatusCode.BadRequest, invalidDate.StatusCode);

        var invertedRange = await _client.GetAsync("/api/transactions?from=2026-12-10&to=2026-12-01");
        Assert.Equal(HttpStatusCode.BadRequest, invertedRange.StatusCode);
    }

    [Fact]
    public async Task MonthlySummary_ReturnsBreakdownAndRejectsInvalidMonth()
    {
        var previousMonth = DateTime.Today.AddMonths(-1).ToString("yyyy-MM");
        var summary = await _client.GetFromJsonAsync<MonthlySummaryDto>($"/api/summary/monthly?month={previousMonth}");

        Assert.NotNull(summary);
        Assert.Equal(previousMonth, summary!.Month);
        Assert.True(summary.Income > 0);
        Assert.True(summary.Expenses > 0);
        Assert.True(summary.ExcludedTotal > 0);
        Assert.NotEmpty(summary.ExpensesByCategory);

        var invalidMonth = await _client.GetAsync("/api/summary/monthly?month=2026-13");
        Assert.Equal(HttpStatusCode.BadRequest, invalidMonth.StatusCode);

        var trend = await _client.GetFromJsonAsync<MonthlyTrendDto>($"/api/summary/trend?month={previousMonth}&months=6");
        Assert.NotNull(trend);
        Assert.Equal(6, trend!.Months.Count);
        Assert.Equal(previousMonth, trend.Months[^1].Month);
    }

    [Fact]
    public async Task SyncAndStatus_AreIdempotentWithoutDuplicatingTransactions()
    {
        var syncResponse = await _client.PostAsync("/api/sync", content: null);
        Assert.Equal(HttpStatusCode.OK, syncResponse.StatusCode);

        var sync = await syncResponse.Content.ReadFromJsonAsync<SyncResult>();
        Assert.NotNull(sync);
        Assert.False(sync!.HasExpiredConsent);
        Assert.Equal(0, sync.Items.Sum(i => i.TransactionsAdded));
        Assert.True(sync.Items.Sum(i => i.TransactionsUpdated) > 0);

        var status = await _client.GetFromJsonAsync<SyncStatusDto>("/api/sync/status");
        Assert.NotNull(status);
        Assert.False(status!.AnyConsentExpired);
        Assert.Equal(2, status.Items.Count);
        Assert.NotNull(status.LastSyncedAt);
    }

    [Fact]
    public async Task Cors_AllowsLocalViteOriginAndBlocksUnknownOrigin()
    {
        using var allowed = new HttpRequestMessage(HttpMethod.Get, "/health");
        allowed.Headers.Add("Origin", "http://127.0.0.1:5173");
        var allowedResp = await _client.SendAsync(allowed);
        Assert.True(allowedResp.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowedValues));
        Assert.Contains("http://127.0.0.1:5173", allowedValues);

        using var blocked = new HttpRequestMessage(HttpMethod.Get, "/health");
        blocked.Headers.Add("Origin", "http://evil.example");
        var blockedResp = await _client.SendAsync(blocked);
        Assert.False(blockedResp.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
            // Ignora arquivo temporário ainda em uso pelo pool SQLite no Windows.
        }
    }
}
