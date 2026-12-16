using System.Net.Http.Json;
using System.Text.Json;
using OpenFinance.Api.Pluggy.Dtos;

namespace OpenFinance.Api.Pluggy;

// Erro devolvido pela Pluggy. Guarda só o status e o código de erro.
// O corpo da resposta pode conter dados financeiros, então nunca entra na mensagem nem no log.
public sealed class PluggyException : Exception
{
    public PluggyException(string operation, int statusCode, string? codeDescription)
        : base($"Pluggy respondeu {statusCode} em {operation}.")
    {
        Operation = operation;
        StatusCode = statusCode;
        CodeDescription = codeDescription;
    }

    public string Operation { get; }
    public int StatusCode { get; }
    public string? CodeDescription { get; }

    public static async Task<PluggyException> FromResponseAsync(
        HttpResponseMessage response,
        string operation,
        CancellationToken ct)
    {
        string? code = null;
        try
        {
            var body = await response.Content.ReadFromJsonAsync<PluggyErrorResponse>(PluggyJson.Options, ct);
            code = body?.CodeDescription;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // Corpo que não é JSON: seguimos só com o status.
        }

        return new PluggyException(operation, (int)response.StatusCode, code);
    }
}
