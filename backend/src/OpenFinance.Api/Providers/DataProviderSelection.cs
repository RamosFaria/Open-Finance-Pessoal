using OpenFinance.Api.Configuration;

namespace OpenFinance.Api.Providers;

public enum DataProviderMode
{
    Fake,
    Pluggy,
}

public static class DataProviderSelection
{
    // Escolhe o provedor por configuração (DataProvider=Fake|Pluggy).
    // Quando não especificado, usa Pluggy se houver credenciais configuradas, ou Fake como padrão.
    public static DataProviderMode Resolve(string? configuredProvider, PluggyOptions pluggy)
    {
        if (string.IsNullOrWhiteSpace(configuredProvider))
        {
            var hasCredentials = !string.IsNullOrWhiteSpace(pluggy.ClientId)
                && !string.IsNullOrWhiteSpace(pluggy.ClientSecret);
            return hasCredentials ? DataProviderMode.Pluggy : DataProviderMode.Fake;
        }

        if (string.Equals(configuredProvider.Trim(), "Fake", StringComparison.OrdinalIgnoreCase))
        {
            return DataProviderMode.Fake;
        }

        if (string.Equals(configuredProvider.Trim(), "Pluggy", StringComparison.OrdinalIgnoreCase))
        {
            return DataProviderMode.Pluggy;
        }

        throw new InvalidOperationException(
            $"Valor inválido para 'DataProvider': '{configuredProvider}'. Use 'Fake' ou 'Pluggy'.");
    }
}
