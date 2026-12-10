using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ParcelFlow.Modules.Users.Infrastructure.Persistence;

/// <summary>
/// La "sesión" con la base de datos del módulo Users.
///
/// - Hereda de IdentityDbContext, que ya define las tablas de Identity
///   (AspNetUsers, AspNetRoles, AspNetUserRoles...). No hay que configurarlas a mano.
/// - Los tres tipos genéricos: nuestro User, roles con Id Guid, y Guid como tipo de clave.
/// - Igual que los demás módulos, todas sus tablas van a su propio schema ("users").
/// </summary>
public sealed class UsersDbContext(DbContextOptions<UsersDbContext> options)
    : IdentityDbContext<User, IdentityRole<Guid>, Guid>(options)
{
    public const string Schema = "users";

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Primero lo de Identity: si no se llama a base, las tablas de Identity no existen en el modelo.
        base.OnModelCreating(builder);

        // Todas las tablas de este DbContext van al schema "users" (no a "public").
        builder.HasDefaultSchema(Schema);
    }
}
