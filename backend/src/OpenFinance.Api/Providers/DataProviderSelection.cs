using OpenFinance.Api.Configuration;

namespace OpenFinance.Api.Providers;

public enum DataProviderMode
{
    Fake,
    Pluggy,
}

public static class DataProviderSelection
{
    // Escolhe o provedor por configuração (DATA_PROVIDER / DataProvider = Fake|Pluggy).
    // Sem valor explícito, o padrão é Fake — mesmo que existam credenciais no ambiente.
    public static DataProviderMode Resolve(string? configuredProvider, PluggyOptions pluggy)
    {
        _ = pluggy;

        if (string.IsNullOrWhiteSpace(configuredProvider)
            || string.Equals(configuredProvider.Trim(), "Fake", StringComparison.OrdinalIgnoreCase))
        {
            return DataProviderMode.Fake;
        }

        if (string.Equals(configuredProvider.Trim(), "Pluggy", StringComparison.OrdinalIgnoreCase))
        {
            return DataProviderMode.Pluggy;
        }

        throw new InvalidOperationException(
            $"Valor inválido para 'DATA_PROVIDER': '{configuredProvider}'. Use 'Fake' ou 'Pluggy'.");
    }
}
