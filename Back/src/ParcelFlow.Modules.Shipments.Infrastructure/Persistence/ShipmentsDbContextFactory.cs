using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ParcelFlow.Modules.Shipments.Infrastructure.Persistence;

/// <summary>
/// Solo lo usa "dotnet ef" (migraciones) en tiempo de diseño, nunca la app en ejecución.
///
/// Sin esta clase, dotnet ef necesitaría arrancar la API para obtener el DbContext.
/// Con ella, las migraciones del módulo se generan desde este mismo proyecto.
/// </summary>
internal sealed class ShipmentsDbContextFactory : IDesignTimeDbContextFactory<ShipmentsDbContext>
{
    public ShipmentsDbContext CreateDbContext(string[] args)
    {
        // Sin fallback en código: no queremos credenciales hardcodeadas en un repo público.
        var connectionString = Environment.GetEnvironmentVariable("PARCELFLOW_DB");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Falta la variable de entorno PARCELFLOW_DB (cadena de conexión de Postgres) necesaria para dotnet ef.");
        }

        var options = new DbContextOptionsBuilder<ShipmentsDbContext>();
        ShipmentsInfrastructureModule.ConfigureDbContext(options, connectionString);

        return new ShipmentsDbContext(options.Options);
    }
}
