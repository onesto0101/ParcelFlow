using ParcelFlow.BuildingBlocks.Application.Security;

namespace ParcelFlow.BuildingBlocks.Infrastructure.Security;

/// <summary>
/// Usuario fijo para cuando la autenticación está apagada (Auth:Enforce = false): el front de Vercel
/// todavía no tiene login (fase 6) y sin esto crear un envío fallaría por no haber usuario.
/// Se comporta como el Customer del seed, nunca como Admin: con la autenticación apagada, cualquiera
/// que llame a la API es este usuario, y no debe poder hacer lo que solo hace un Admin.
/// Se elimina en la fase 6, cuando el front tenga login y el switch desaparezca.
/// </summary>
public sealed class FixedCurrentUser : ICurrentUser
{
    // Generado con [guid]::NewGuid() en la fase 2; usar el mismo literal en la migración y en el seed.
    public static readonly Guid FixedUserId =
        new("7cd11434-436d-4dc3-93bf-beee4df5d6be");

    public Guid UserId => FixedUserId;

    public bool IsInRole(string role) => role == Roles.Customer;
}