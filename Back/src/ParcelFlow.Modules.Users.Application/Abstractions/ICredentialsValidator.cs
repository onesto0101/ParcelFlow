namespace ParcelFlow.Modules.Users.Application.Abstractions;

/// <summary>
/// Comprueba email + contraseña. Application define QUÉ necesita; Infrastructure lo implementa
/// con UserManager de Identity (mismo patrón que IShipmentRepository).
/// </summary>
public interface ICredentialsValidator
{
    /// <summary>
    /// Devuelve el usuario verificado, o null si el email no existe O la contraseña no coincide.
    /// Los dos casos devuelven lo mismo a propósito: quien llama no debe poder distinguirlos
    /// (así nadie averigua qué emails están registrados).
    /// </summary>
    Task<VerifiedUser?> ValidateAsync(string email, string password, CancellationToken cancellationToken);
}
