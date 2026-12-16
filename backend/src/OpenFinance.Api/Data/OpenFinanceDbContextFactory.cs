using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OpenFinance.Api.Data;

// Permite rodar "dotnet ef migrations add" e "dotnet ef database update"
// sem precisar subir o servidor HTTP nem ter credenciais da Pluggy configuradas.
public sealed class OpenFinanceDbContextFactory : IDesignTimeDbContextFactory<OpenFinanceDbContext>
{
    public OpenFinanceDbContext CreateDbContext(string[] args)
    {
        var connectionString = DatabasePath.ConnectionString(DatabasePath.FindProjectDirectory());

        var options = new DbContextOptionsBuilder<OpenFinanceDbContext>()
            .UseSqlite(connectionString)
            .Options;

        return new OpenFinanceDbContext(options);
    }
}
