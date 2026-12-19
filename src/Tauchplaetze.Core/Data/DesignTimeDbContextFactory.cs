using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Data;

/// <remarks>
/// Nur für `dotnet ef migrations add`. Die Tools brauchen keine laufende Datenbank.
/// Identity liest die Version seines Schemas aus den `IdentityOptions`, darum braucht der Kontext die Services der Konten.
/// </remarks>
internal class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TauchplaetzeDbContext>
{
    public TauchplaetzeDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TauchplaetzeDbContext>();
        options.UseTauchplaetzeSqlServer("Server=localhost;Database=tauchplaetze;Trusted_Connection=True");
        options.UseApplicationServiceProvider(AccountServices());
        return new TauchplaetzeDbContext(options.Options);
    }

    private static ServiceProvider AccountServices()
    {
        var services = new ServiceCollection();
        new AccountsModule().Register(services);
        return services.BuildServiceProvider();
    }
}
