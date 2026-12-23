using OpenFinance.Api.Configuration;

LocalConfiguration.ApplyToEnvironment();

var builder = DistributedApplication.CreateBuilder(args);

// Por padrão sobe em modo Fake (demo offline, sem precisar de credenciais).
// Para usar a Pluggy, defina DATA_PROVIDER=Pluggy no .env da raiz do repositório.
var dataProvider = builder.Configuration["DATA_PROVIDER"]
    ?? builder.Configuration["DataProvider"]
    ?? "Fake";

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
    .WithEnvironment("DATA_PROVIDER", dataProvider)
    .WithEnvironment("DataProvider", dataProvider);

var categoriesPath = builder.Configuration["CATEGORIES_PATH"]
    ?? builder.Configuration["CategoriesPath"];
if (!string.IsNullOrWhiteSpace(categoriesPath))
{
    api.WithEnvironment("CATEGORIES_PATH", categoriesPath);
}

var dataDir = builder.Configuration["DATA_DIR"] ?? builder.Configuration["DataDir"];
if (!string.IsNullOrWhiteSpace(dataDir))
{
    api.WithEnvironment("DATA_DIR", dataDir);
}

var sqlitePath = builder.Configuration["SQLITE_PATH"] ?? builder.Configuration["SqlitePath"];
if (!string.IsNullOrWhiteSpace(sqlitePath))
{
    api.WithEnvironment("SQLITE_PATH", sqlitePath);
}

if (string.Equals(dataProvider, "Pluggy", StringComparison.OrdinalIgnoreCase))
{
    var clientId = builder.Configuration["CLIENT_ID"] ?? builder.Configuration["Pluggy:ClientId"] ?? "";
    var clientSecret = builder.Configuration["CLIENT_SECRET"] ?? builder.Configuration["Pluggy:ClientSecret"] ?? "";
    var itemIds = LocalConfiguration.ParseItemIds(
        builder.Configuration["ITEM_IDS"]
        ?? string.Join(',', builder.Configuration.GetSection("Pluggy:ItemIds").GetChildren().Select(c => c.Value)));

    api.WithEnvironment("CLIENT_ID", clientId)
       .WithEnvironment("CLIENT_SECRET", clientSecret)
       .WithEnvironment("Pluggy__ClientId", clientId)
       .WithEnvironment("Pluggy__ClientSecret", clientSecret)
       .WithEnvironment("ITEM_IDS", string.Join(',', itemIds));

    for (var i = 0; i < itemIds.Count; i++)
    {
        api.WithEnvironment($"Pluggy__ItemIds__{i}", itemIds[i]);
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
