using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ParcelFlow.Modules.Users.Infrastructure.Persistence;

/// <summary>
/// Solo lo usa "dotnet ef" (migraciones) en tiempo de diseño, nunca la app en ejecución.
/// Mismo patrón que ShipmentsDbContextFactory.
/// </summary>
internal sealed class UsersDbContextFactory : IDesignTimeDbContextFactory<UsersDbContext>
{
    // Solo para desarrollo local (coincide con docker-compose.yml). Se puede sobreescribir
    // con la variable de entorno PARCELFLOW_DB.
    private const string LocalConnectionString =
        "Host=localhost;Port=5432;Database=parcelflow;Username=parcelflow;Password=parcelflow";

    public UsersDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("PARCELFLOW_DB") ?? LocalConnectionString;

        var options = new DbContextOptionsBuilder<UsersDbContext>();
        UsersInfrastructureModule.ConfigureDbContext(options, connectionString);

        return new UsersDbContext(options.Options);
    }
}
