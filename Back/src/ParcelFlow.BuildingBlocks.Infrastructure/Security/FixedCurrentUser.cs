using ParcelFlow.BuildingBlocks.Application.Security;

namespace ParcelFlow.BuildingBlocks.Infrastructure.Security;

/// <summary>
/// Implementación temporal que devuelve un identificador de usuario fijo mientras no exista autenticación.
/// Existe para que el dominio y los handlers ya trabajen con un usuario actual sin depender del body de la petición,
/// y se eliminará en la fase 3 al sustituirse por la implementación basada en el token JWT.
/// </summary>
public sealed class FixedCurrentUser : ICurrentUser
{
    // Generado con [guid]::NewGuid() para uso temporal en fase 2; usar el mismo literal en la migración.
    public static readonly Guid FixedUserId =
        new("7cd11434-436d-4dc3-93bf-beee4df5d6be");

    public Guid UserId => FixedUserId;
}