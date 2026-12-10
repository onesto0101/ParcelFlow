using Microsoft.AspNetCore.Identity;

namespace ParcelFlow.Modules.Users.Infrastructure.Persistence;

/// <summary>
/// Usuario de ParcelFlow. Hereda todo de Identity (email, hash de contraseña, lockout...).
///
/// - IdentityUser&lt;Guid&gt;: el Id es Guid (no string, que es lo que trae Identity por defecto)
///   para que coincida con Shipment.CustomerId y con el "sub" del JWT.
/// - Vive en Infrastructure y no en un proyecto Domain: hoy no tiene reglas de negocio propias,
///   solo los datos que Identity necesita para autenticar.
/// </summary>
public sealed class User : IdentityUser<Guid>
{
}
