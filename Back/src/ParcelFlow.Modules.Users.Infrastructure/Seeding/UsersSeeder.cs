using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ParcelFlow.Modules.Users.Infrastructure.Persistence;

namespace ParcelFlow.Modules.Users.Infrastructure.Seeding;

/// <summary>
/// Crea los roles y los usuarios iniciales al arrancar. Idempotente: cada paso (rol, usuario,
/// asignación de rol) se comprueba por separado, así un arranque que falló a medias se repara solo.
///
/// - Ids fijos y búsqueda por Id: el Customer 7cd11434-... es el dueño de los envíos que ya existen
///   en la BD (backfill de la migración AddShipmentCustomerId). Buscar por email fallaría si el email
///   cambia en la configuración.
/// - La contraseña solo se usa al CREAR el usuario. Cambiar la variable después no la cambia.
/// - Falta la contraseña → se salta ese usuario con un warning (la app funciona sin él).
///   Identity rechaza algo (p. ej. contraseña que no cumple la política) → excepción:
///   es configuración inválida, igual que una clave JWT corta. El mensaje nunca incluye la contraseña.
/// </summary>
internal sealed class UsersSeeder(
    RoleManager<IdentityRole<Guid>> roleManager,
    UserManager<User> userManager,
    IConfiguration configuration,
    ILogger logger)
{
    public const string CustomerRole = "Customer";
    public const string AdminRole = "Admin";

    // Literal y no FixedCurrentUser.FixedUserId: esa clase desaparece en la fase 4.
    // Debe coincidir con el literal de la migración AddShipmentCustomerId.
    public static readonly Guid CustomerId = Guid.Parse("7cd11434-436d-4dc3-93bf-beee4df5d6be");
    public static readonly Guid AdminId = Guid.Parse("ae78f08f-607a-443c-95f3-2baf14e06fb4");

    public async Task SeedAsync()
    {
        await EnsureRoleAsync(CustomerRole);
        await EnsureRoleAsync(AdminRole);

        await EnsureUserAsync(CustomerId, "Seed:CustomerEmail", "Seed:CustomerPassword", CustomerRole);
        await EnsureUserAsync(AdminId, "Seed:AdminEmail", "Seed:AdminPassword", AdminRole);
    }

    private async Task EnsureRoleAsync(string roleName)
    {
        if (await roleManager.RoleExistsAsync(roleName))
        {
            return;
        }

        var result = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
        ThrowIfFailed(result, $"crear el rol {roleName}");
    }

    private async Task EnsureUserAsync(Guid id, string emailKey, string passwordKey, string roleName)
    {
        var user = await userManager.FindByIdAsync(id.ToString());

        if (user is null)
        {
            var email = configuration[emailKey];
            var password = configuration[passwordKey];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning(
                    "Seed: no se crea el usuario {Role} porque falta {EmailKey} o {PasswordKey} en la configuración.",
                    roleName, emailKey, passwordKey);
                return;
            }

            // Identity exige UserName; usamos el email, que es lo que el usuario escribirá en el login.
            user = new User { Id = id, UserName = email, Email = email };

            var created = await userManager.CreateAsync(user, password);
            ThrowIfFailed(created, $"crear el usuario {roleName}");

            logger.LogInformation("Seed: usuario {Role} creado con Id {UserId}.", roleName, id);
        }

        // Fuera del if: un usuario que ya existía pero se quedó sin rol (arranque fallido) se repara.
        if (!await userManager.IsInRoleAsync(user, roleName))
        {
            var added = await userManager.AddToRoleAsync(user, roleName);
            ThrowIfFailed(added, $"asignar el rol {roleName}");
        }
    }

    private static void ThrowIfFailed(IdentityResult result, string action)
    {
        if (result.Succeeded)
        {
            return;
        }

        // Code + Description de Identity (p. ej. "PasswordRequiresDigit"): dicen qué corregir
        // sin repetir la contraseña.
        var errors = string.Join("; ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));
        throw new InvalidOperationException($"Seed: no se pudo {action}. {errors}");
    }
}
