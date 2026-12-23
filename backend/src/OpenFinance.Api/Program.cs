using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OpenFinance.Api.Categorization;
using OpenFinance.Api.Configuration;
using OpenFinance.Api.Data;
using OpenFinance.Api.Endpoints;
using OpenFinance.Api.Pluggy;
using OpenFinance.Api.Providers;
using OpenFinance.Api.Services;

LocalConfiguration.ApplyToEnvironment();

var builder = WebApplication.CreateBuilder(args);

// OpenTelemetry (logs, traces e métricas), health checks e descoberta de serviços do Aspire.
builder.AddServiceDefaults();

// Fora de container, escuta SOMENTE em 127.0.0.1:5106 (nunca em 0.0.0.0).
// Dentro de container Docker, escuta na interface interna do container e o docker-compose.yml
// publica a porta exclusivamente em 127.0.0.1 no host.
var runningInContainer = LocalPaths.IsRunningInContainer();

builder.WebHost.ConfigureKestrel(options =>
{
    options.Listen(runningInContainer ? IPAddress.Any : IPAddress.Loopback, 5106);
});

var pluggySnapshot = builder.Configuration.GetSection(PluggyOptions.SectionName).Get<PluggyOptions>() ?? new PluggyOptions();
var providerMode = DataProviderSelection.Resolve(
    builder.Configuration["DATA_PROVIDER"] ?? builder.Configuration["DataProvider"],
    pluggySnapshot);

var pluggyOptionsBuilder = builder.Services.AddOptions<PluggyOptions>()
    .Bind(builder.Configuration.GetSection(PluggyOptions.SectionName));

// Só exige credenciais e itemIds na inicialização quando o modo ativo for Pluggy.
if (providerMode == DataProviderMode.Pluggy)
{
    pluggyOptionsBuilder
        .ValidateDataAnnotations()
        .Validate(
            options => options.ItemIds.Any(id => !string.IsNullOrWhiteSpace(id)),
            "Configure ITEM_IDS com pelo menos um itemId da sua conta Pluggy.")
        .ValidateOnStart();
}

// CORS restrito apenas à origem local do site Vite (porta 5173).
const string LocalWebCorsPolicy = "LocalWeb";
builder.Services.AddCors(options =>
{
    options.AddPolicy(LocalWebCorsPolicy, policy =>
    {
        policy
            .WithOrigins("http://127.0.0.1:5173", "http://localhost:5173")
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? DatabasePath.ResolveConnectionString(
        builder.Configuration,
        builder.Environment.ContentRootPath,
        demo: providerMode == DataProviderMode.Fake);

builder.Services.AddDbContext<OpenFinanceDbContext>(options =>
    options.UseSqlite(connectionString));

var rulesPath = LocalPaths.ResolveCategoriesPath(builder.Configuration, builder.Environment.ContentRootPath);
builder.Services.AddSingleton<ICategoryRulesProvider>(_ => new FileCategoryRulesProvider(rulesPath));

builder.Services.AddSingleton(TimeProvider.System);

if (providerMode == DataProviderMode.Pluggy)
{
    builder.Services.AddSingleton<IPluggyAuthService, PluggyAuthService>();
    builder.Services.AddTransient<PluggyAuthHandler>();

    // Cliente só para autenticação (sem handler, para não criar um laço).
    builder.Services.AddHttpClient(PluggyHttpClients.Auth, (sp, client) =>
        PluggyHttpClients.ConfigureBaseAddress(client, sp.GetRequiredService<IOptions<PluggyOptions>>().Value));

    // Cliente de leitura: todas as chamadas passam pelo PluggyAuthHandler.
    builder.Services.AddHttpClient<PluggyClient>((sp, client) =>
            PluggyHttpClients.ConfigureBaseAddress(client, sp.GetRequiredService<IOptions<PluggyOptions>>().Value))
        .AddHttpMessageHandler<PluggyAuthHandler>();

    builder.Services.AddScoped<IBankDataProvider, PluggyProvider>();
}
else
{
    builder.Services.AddSingleton<IBankDataProvider>(sp =>
        new FakeProvider(sp.GetRequiredService<TimeProvider>()));
}

builder.Services.AddScoped<SyncService>();
builder.Services.AddScoped<FinanceQueryService>();

var app = builder.Build();

// Aplica migrations pendentes ao iniciar o servidor, reaplica regras de categoria em transações já salvas
// e, no modo demo, faz uma carga inicial se o banco estiver vazio.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OpenFinanceDbContext>();
    db.Database.Migrate();

    var rules = await scope.ServiceProvider.GetRequiredService<ICategoryRulesProvider>().GetAsync();
    var stored = await db.Transactions.ToListAsync();
    var changed = false;
    foreach (var tx in stored)
    {
        var cat = rules.Categorize(tx.Description, tx.Category);
        if (tx.AppCategory != cat.Category || tx.ExcludedFromTotals != cat.ExcludeFromTotals)
        {
            tx.AppCategory = cat.Category;
            tx.ExcludedFromTotals = cat.ExcludeFromTotals;
            changed = true;
        }
    }

    if (changed)
    {
        await db.SaveChangesAsync();
    }

    if (providerMode == DataProviderMode.Fake && !await db.Items.AnyAsync())
    {
        var sync = scope.ServiceProvider.GetRequiredService<SyncService>();
        await sync.SyncAllAsync();
    }
}

app.Logger.LogInformation("Provedor de dados ativo: {Provider}. Categorias: {RulesPath}.", providerMode, rulesPath);

app.UseCors(LocalWebCorsPolicy);

app.MapDefaultEndpoints();
app.MapGet("/health", () => Results.Ok(new { status = "ok", provider = providerMode.ToString() }));
app.MapFinanceEndpoints();
app.MapSyncEndpoints();

app.Run();

public partial class Program;
