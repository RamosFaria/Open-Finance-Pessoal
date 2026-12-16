using OpenFinance.Api.Configuration;

namespace OpenFinance.Api.Pluggy;

public static class PluggyHttpClients
{
    // Cliente sem o PluggyAuthHandler, usado só para POST /auth.
    public const string Auth = "PluggyAuth";

    public static void ConfigureBaseAddress(HttpClient client, PluggyOptions options)
    {
        // Termina com "/" para que caminhos relativos ("items/{id}") sejam anexados corretamente.
        client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(30);
    }
}
