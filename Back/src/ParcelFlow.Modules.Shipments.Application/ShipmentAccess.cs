using ParcelFlow.BuildingBlocks.Application.Security;
using ParcelFlow.Modules.Shipments.Domain;

namespace ParcelFlow.Modules.Shipments.Application;

/// <summary>
/// Filtro de propietario (anti-IDOR): un Customer solo ve y toca SUS envíos; el Admin, todos.
/// Es la otra mitad de la autorización: la política del endpoint dice "puedes hacer esta acción",
/// esto dice "sobre ESTE envío". Vive aquí y no en el dominio porque es seguridad, no negocio.
///
/// Envío ajeno = 404 idéntico al de uno que no existe (mismo code y mensaje): así nadie puede
/// probar Ids o guías para descubrir qué envíos existen ni de quién son.
/// </summary>
internal static class ShipmentAccess
{
    /// <summary>Para listados: null = sin filtro (Admin); si no, el Id del cliente cuyos envíos se ven.</summary>
    public static Guid? OwnerFilter(this ICurrentUser currentUser) =>
        currentUser.IsInRole(Roles.Admin) ? null : currentUser.UserId;

    /// <summary>Para un envío ya cargado: ¿puede este usuario verlo o modificarlo?</summary>
    public static bool CanAccess(this ICurrentUser currentUser, Shipment shipment) =>
        currentUser.IsInRole(Roles.Admin) || shipment.CustomerId == currentUser.UserId;
}
