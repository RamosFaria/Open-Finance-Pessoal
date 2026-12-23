using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using OpenFinance.Api.Configuration;

namespace OpenFinance.Api.Data;

// Permite rodar "dotnet ef migrations add" e "dotnet ef database update"
// sem precisar subir o servidor HTTP nem ter credenciais da Pluggy configuradas.
public sealed class OpenFinanceDbContextFactory : IDesignTimeDbContextFactory<OpenFinanceDbContext>
{
    public OpenFinanceDbContext CreateDbContext(string[] args)
    {
        LocalConfiguration.ApplyToEnvironment();

        var configuration = new ConfigurationBuilder()
            .AddEnvironmentVariables()
            .Build();

        var connectionString = DatabasePath.ResolveConnectionString(
            configuration,
            DatabasePath.FindProjectDirectory(),
            demo: true);

        var options = new DbContextOptionsBuilder<OpenFinanceDbContext>()
            .UseSqlite(connectionString)
            .Options;

        return new OpenFinanceDbContext(options);
    }
}
