using Microsoft.AspNetCore.Identity;
using ParcelFlow.Modules.Users.Application.Abstractions;
using ParcelFlow.Modules.Users.Infrastructure.Persistence;

namespace ParcelFlow.Modules.Users.Infrastructure.Authentication;

/// <summary>
/// Implementa ICredentialsValidator con UserManager de Identity.
/// CheckPasswordAsync compara contra el hash guardado (PBKDF2 con sal): la contraseña nunca
/// se guarda ni se compara en claro.
///
/// Pendiente (fase 7): si el email no existe se responde más rápido que si existe (no se calcula
/// el hash), y eso podría delatar qué emails existen midiendo tiempos. Tampoco hay bloqueo tras
/// varios intentos fallidos (lockout).
/// </summary>
internal sealed class CredentialsValidator(UserManager<User> userManager) : ICredentialsValidator
{
    public async Task<VerifiedUser?> ValidateAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null || !await userManager.CheckPasswordAsync(user, password))
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);

        return new VerifiedUser(user.Id, [.. roles]);
    }
}
