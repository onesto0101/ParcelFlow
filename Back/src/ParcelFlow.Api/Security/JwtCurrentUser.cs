using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using ParcelFlow.BuildingBlocks.Application.Security;

namespace ParcelFlow.Api.Security;

/// <summary>
/// Usuario actual leído del JWT ya validado por UseAuthentication (firma, iss, aud, exp).
/// Se registra Scoped: una instancia por petición, así nunca se mezcla el usuario de dos peticiones.
///
/// No lee nada en el constructor, solo al acceder a UserId o IsInRole: en una petición anónima
/// (login, tracking público) el contenedor puede construirlo sin que falle, mientras nadie lo use.
///
/// Si falta el "sub" o no es un Guid lanza InvalidOperationException (→ 500): con la FallbackPolicy
/// ninguna petición sin token llega al handler, y el token solo lo firmamos nosotros, así que
/// llegar aquí es un bug nuestro (endpoint sin proteger o token mal emitido), no un error del cliente.
/// </summary>
internal sealed class JwtCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid UserId
    {
        get
        {
            var sub = Principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

            if (!Guid.TryParse(sub, out var userId) || userId == Guid.Empty)
                throw new InvalidOperationException(
                    "El usuario actual no tiene un claim 'sub' válido. ¿Falta proteger el endpoint?");

            return userId;
        }
    }

    // Funciona con "role" porque la API valida con RoleClaimType = "role" (Program.cs).
    public bool IsInRole(string role) => Principal.IsInRole(role);

    private ClaimsPrincipal Principal =>
        httpContextAccessor.HttpContext?.User
        ?? throw new InvalidOperationException("No hay petición HTTP en curso: ICurrentUser solo se usa dentro de una petición.");
}
