namespace ParcelFlow.BuildingBlocks.Application.Security;

/// <summary>
/// Representa el usuario actual del contexto de ejecución.
/// Nunca devuelve Guid.Empty; las peticiones sin autenticar se rechazan antes de llegar al handler.
/// Si no hay usuario, la implementación lanza una excepción.
/// </summary>
public interface ICurrentUser
{
    Guid UserId { get; }

    /// <summary>Usa las constantes de <see cref="Roles"/>, nunca un literal.</summary>
    bool IsInRole(string role);
}