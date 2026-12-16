using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using OpenFinance.Api.Pluggy;
using OpenFinance.Api.Tests.Helpers;
using Microsoft.Extensions.Options;
using OpenFinance.Api.Configuration;

namespace OpenFinance.Api.Tests;

public class PluggyAuthHandlerTests
{
    [Fact]
    public async Task Handler_RenewsKeyAndRetriesOnce_AfterUnauthorized()
    {
        // A primeira chave ("old") já está vencida na API; a segunda ("new") funciona.
        var keys = new Queue<string>(["old", "new"]);
        var authHandler = new ScriptedHandler(_ => Http.Json(HttpStatusCode.OK, $"{{\"apiKey\":\"{keys.Dequeue()}\"}}"));
        var auth = new PluggyAuthService(
            new SingleClientFactory(Http.Client(authHandler)),
            Options.Create(new PluggyOptions { ClientId = "id", ClientSecret = "secret" }),
            new FakeTime(DateTimeOffset.UtcNow),
            NullLogger<PluggyAuthService>.Instance);

        var apiHandler = new ScriptedHandler(req =>
            req.Headers.GetValues("X-API-KEY").Single() == "old"
                ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
                : Http.Json(HttpStatusCode.OK, "{}"));

        var pipeline = new PluggyAuthHandler(auth) { InnerHandler = apiHandler };
        var client = Http.Client(pipeline);

        var response = await client.GetAsync("items/abc");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var keysUsed = apiHandler.Requests.Select(r => r.Headers.GetValues("X-API-KEY").Single()).ToList();
        Assert.Equal(["old", "new"], keysUsed);
    }
}
