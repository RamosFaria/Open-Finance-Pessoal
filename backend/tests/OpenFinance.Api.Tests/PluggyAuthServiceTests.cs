using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OpenFinance.Api.Configuration;
using OpenFinance.Api.Pluggy;
using OpenFinance.Api.Tests.Helpers;

namespace OpenFinance.Api.Tests;

public class PluggyAuthServiceTests
{
    private static PluggyOptions Options() => new()
    {
        ClientId = "client-id-teste",
        ClientSecret = "client-secret-teste",
    };

    [Fact]
    public async Task GetApiKey_ReusesKey_UntilLifetimeEnds()
    {
        var keys = new Queue<string>(["key-1", "key-2"]);
        var authHandler = new ScriptedHandler(_ => Http.Json(HttpStatusCode.OK, $"{{\"apiKey\":\"{keys.Dequeue()}\"}}"));
        var time = new FakeTime(DateTimeOffset.Parse("2026-12-11T10:00:00Z"));
        var auth = new PluggyAuthService(
            new SingleClientFactory(Http.Client(authHandler)),
            Microsoft.Extensions.Options.Options.Create(Options()),
            time,
            NullLogger<PluggyAuthService>.Instance);

        Assert.Equal("key-1", await auth.GetApiKeyAsync());
        Assert.Equal("key-1", await auth.GetApiKeyAsync());
        Assert.Single(authHandler.Requests);

        // Passou da janela de renovação (90 min): deve pedir uma chave nova.
        time.Now = time.Now.AddMinutes(91);

        Assert.Equal("key-2", await auth.GetApiKeyAsync());
        Assert.Equal(2, authHandler.Requests.Count);
    }

    [Fact]
    public async Task GetApiKey_ThrowsWithCode_WhenClientSecretExpired()
    {
        var authHandler = new ScriptedHandler(_ => Http.Json(
            HttpStatusCode.Unauthorized,
            "{\"code\":401,\"codeDescription\":\"CLIENT_SECRET_EXPIRED\",\"message\":\"expired\"}"));
        var auth = new PluggyAuthService(
            new SingleClientFactory(Http.Client(authHandler)),
            Microsoft.Extensions.Options.Options.Create(Options()),
            new FakeTime(DateTimeOffset.UtcNow),
            NullLogger<PluggyAuthService>.Instance);

        var ex = await Assert.ThrowsAsync<PluggyException>(() => auth.GetApiKeyAsync());

        Assert.Equal(401, ex.StatusCode);
        Assert.Equal("CLIENT_SECRET_EXPIRED", ex.CodeDescription);
    }
}
