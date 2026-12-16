var builder = DistributedApplication.CreateBuilder(args);

// Por padrão sobe em modo Fake (demo offline, sem precisar de credenciais).
// Para usar a Pluggy real pelo AppHost, defina DataProvider=Pluggy e configure os segredos no user-secrets do AppHost.
var dataProvider = builder.Configuration["DataProvider"];
if (string.IsNullOrWhiteSpace(dataProvider))
{
    dataProvider = "Fake";
}

var api = builder.AddDotnetProject("api", "../OpenFinance.Api/OpenFinance.Api.csproj", options =>
    {
        options.LaunchProfileName = "http";
    })
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = 5106;
        endpoint.TargetPort = 5106;
        endpoint.IsProxied = false;
    })
    .WithEnvironment("DataProvider", dataProvider);

if (string.Equals(dataProvider, "Pluggy", StringComparison.OrdinalIgnoreCase))
{
    // Segredos lidos de user-secrets / variáveis de ambiente do AppHost (Parameters:pluggy-client-id e Parameters:pluggy-client-secret).
    var pluggyClientId = builder.AddParameter("pluggy-client-id", secret: true);
    var pluggyClientSecret = builder.AddParameter("pluggy-client-secret", secret: true);

    api.WithEnvironment("Pluggy__ClientId", pluggyClientId)
       .WithEnvironment("Pluggy__ClientSecret", pluggyClientSecret);

    var itemIds = builder.Configuration
        .GetSection("Pluggy:ItemIds")
        .GetChildren()
        .Select(c => c.Value)
        .Where(v => !string.IsNullOrWhiteSpace(v))
        .ToArray();
    for (var i = 0; i < itemIds.Length; i++)
    {
        api.WithEnvironment($"Pluggy__ItemIds__{i}", itemIds[i]!);
    }
}

// Site React (Vite) na pasta ../../../web relativa ao AppHost, na porta fixa 5173 (alinhada ao CORS da API).
builder.AddViteApp("web", "../../../web")
    .WithReference(api)
    .WaitFor(api)
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = 5173;
        endpoint.TargetPort = 5173;
        endpoint.IsProxied = false;
    })
    .WithEnvironment("VITE_API_URL", "http://127.0.0.1:5106");

builder.Build().Run();
