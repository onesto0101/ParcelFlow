using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ParcelFlow.Modules.Deliveries.Infrastructure.Persistence;

/// <summary>Solo para "dotnet ef" (migraciones). Igual que ShipmentsDbContextFactory.</summary>
internal sealed class DeliveriesDbContextFactory : IDesignTimeDbContextFactory<DeliveriesDbContext>
{
    public DeliveriesDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("PARCELFLOW_DB");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Falta la variable de entorno PARCELFLOW_DB (cadena de conexión de Postgres) necesaria para dotnet ef.");
        }

        var options = new DbContextOptionsBuilder<DeliveriesDbContext>();
        DeliveriesInfrastructureModule.ConfigureDbContext(options, connectionString);

        return new DeliveriesDbContext(options.Options);
    }
}
