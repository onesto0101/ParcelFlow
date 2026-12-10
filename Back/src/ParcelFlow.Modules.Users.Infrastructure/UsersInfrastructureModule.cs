using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using ParcelFlow.Modules.Users.Infrastructure.Authentication;
using ParcelFlow.Modules.Users.Infrastructure.Persistence;

namespace ParcelFlow.Modules.Users.Infrastructure;

/// <summary>
/// Registro del módulo. La API llamará a services.AddUsersInfrastructure(connectionString).
/// </summary>
public static class UsersInfrastructureModule
{
    public static IServiceCollection AddUsersInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<UsersDbContext>(options => ConfigureDbContext(options, connectionString));

        // AddIdentityCore y no AddIdentity: AddIdentity registra además autenticación por cookies
        // y SignInManager, y esta API autentica con JWT. Core solo trae UserManager y el hasher;
        // los roles se añaden explícitamente.
        services.AddIdentityCore<User>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<UsersDbContext>();

        // Opciones del JWT, validadas AL ARRANCAR. Sin ValidateOnStart la validación sería perezosa:
        // la API arrancaría "bien" y fallaría la primera vez que alguien pidiera las opciones.
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    /// <summary>
    /// Aplica las migraciones pendientes del módulo. Mismo patrón que los demás módulos:
    /// scope propio porque el DbContext es Scoped y al arrancar no hay ninguna petición.
    /// </summary>
    public static async Task MigrateUsersDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    /// <summary>
    /// Configuración compartida por la app y por las herramientas de migraciones (dotnet ef).
    /// </summary>
    internal static void ConfigureDbContext(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            // Historial de migraciones propio, dentro del schema "users".
            npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, UsersDbContext.Schema));
}
