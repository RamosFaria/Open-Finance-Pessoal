using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenFinance.Api.Configuration;
using OpenFinance.Api.Pluggy.Dtos;

namespace OpenFinance.Api.Pluggy;

public interface IPluggyAuthService
{
    Task<string> GetApiKeyAsync(CancellationToken ct = default);
    Task InvalidateAsync(string apiKey, CancellationToken ct = default);
}

// Obtém a API Key com POST /auth e a guarda em memória.
// A Pluggy expira a chave em 2 horas: renovamos com folga, ou quando a API responde 401.
// O SemaphoreSlim impede que requisições simultâneas renovem a chave ao mesmo tempo.
public sealed class PluggyAuthService(
    IHttpClientFactory httpClientFactory,
    IOptions<PluggyOptions> options,
    TimeProvider timeProvider,
    ILogger<PluggyAuthService> logger) : IPluggyAuthService, IDisposable
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(90);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _apiKey;
    private DateTimeOffset _expiresAt;

    public async Task<string> GetApiKeyAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (_apiKey is null || timeProvider.GetUtcNow() >= _expiresAt)
            {
                _apiKey = await RequestApiKeyAsync(ct);
                _expiresAt = timeProvider.GetUtcNow() + Lifetime;
            }

            return _apiKey;
        }
        finally
        {
            _gate.Release();
        }
    }

    // Descarta a chave que falhou, mas só se ela ainda for a atual.
    // Assim, se outra requisição já renovou a chave, não renovamos de novo.
    public async Task InvalidateAsync(string apiKey, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (_apiKey == apiKey)
            {
                _apiKey = null;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<string> RequestApiKeyAsync(CancellationToken ct)
    {
        var client = httpClientFactory.CreateClient(PluggyHttpClients.Auth);
        var credentials = new PluggyAuthRequest
        {
            ClientId = options.Value.ClientId,
            ClientSecret = options.Value.ClientSecret,
        };

        using var response = await client.PostAsJsonAsync("auth", credentials, PluggyJson.Options, ct);

        if (!response.IsSuccessStatusCode)
        {
            var error = await PluggyException.FromResponseAsync(response, "POST /auth", ct);
            logger.LogWarning(
                "Falha ao autenticar na Pluggy: status {StatusCode}, codigo {Code}",
                error.StatusCode,
                error.CodeDescription);
            throw error;
        }

        var body = await response.Content.ReadFromJsonAsync<PluggyAuthResponse>(PluggyJson.Options, ct);
        var apiKey = body?.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("A Pluggy não retornou uma API Key.");
        }

        logger.LogInformation("API Key da Pluggy renovada.");
        return apiKey;
    }

    public void Dispose() => _gate.Dispose();
}
