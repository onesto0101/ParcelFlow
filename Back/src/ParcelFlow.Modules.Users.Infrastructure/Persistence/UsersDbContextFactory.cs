using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ParcelFlow.Modules.Users.Infrastructure.Persistence;

/// <summary>
/// Solo lo usa "dotnet ef" (migraciones) en tiempo de diseño, nunca la app en ejecución.
/// Mismo patrón que ShipmentsDbContextFactory.
/// </summary>
internal sealed class UsersDbContextFactory : IDesignTimeDbContextFactory<UsersDbContext>
{
    public UsersDbContext CreateDbContext(string[] args)
    {
        // Sin fallback en código: no queremos credenciales hardcodeadas en un repo público.
        var connectionString = Environment.GetEnvironmentVariable("PARCELFLOW_DB");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Falta la variable de entorno PARCELFLOW_DB (cadena de conexión de Postgres) necesaria para dotnet ef.");
        }

        var options = new DbContextOptionsBuilder<UsersDbContext>();
        UsersInfrastructureModule.ConfigureDbContext(options, connectionString);

        return new UsersDbContext(options.Options);
    }
}
