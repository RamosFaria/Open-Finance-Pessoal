using System.Net;

namespace OpenFinance.Api.Pluggy;

// Anexa o X-API-KEY em cada chamada à Pluggy.
// Se a Pluggy responder 401 (chave vencida), descarta a chave, pega outra e tenta de novo uma vez.
public sealed class PluggyAuthHandler(IPluggyAuthService auth) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var apiKey = await auth.GetApiKeyAsync(ct);
        var response = await SendWithKeyAsync(request, apiKey, ct);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        response.Dispose();
        await auth.InvalidateAsync(apiKey, ct);
        var renewedKey = await auth.GetApiKeyAsync(ct);
        return await SendWithKeyAsync(request, renewedKey, ct);
    }

    private async Task<HttpResponseMessage> SendWithKeyAsync(HttpRequestMessage original, string apiKey, CancellationToken ct)
    {
        // Usamos só GET (sem corpo), então é seguro recriar a requisição para reenviá-la.
        using var request = new HttpRequestMessage(original.Method, original.RequestUri);
        request.Headers.Add("X-API-KEY", apiKey);
        return await base.SendAsync(request, ct);
    }
}
