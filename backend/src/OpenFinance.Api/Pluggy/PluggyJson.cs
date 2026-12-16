using System.Text.Json;

namespace OpenFinance.Api.Pluggy;

internal static class PluggyJson
{
    // Padrão web: camelCase e leitura sem diferenciar maiúsculas.
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}
