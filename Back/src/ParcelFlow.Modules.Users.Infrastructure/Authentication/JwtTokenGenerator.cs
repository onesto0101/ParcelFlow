using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ParcelFlow.Modules.Users.Application.Abstractions;

namespace ParcelFlow.Modules.Users.Infrastructure.Authentication;

/// <summary>
/// Emite el JWT con la MISMA configuración (JwtOptions) que la API usa para validarlo:
/// mismo emisor, misma audiencia, misma clave, mismo algoritmo (HS256).
///
/// Claims:
///   sub  → Id del usuario. Es lo que leerá JwtCurrentUser (fase 4) y acabará en Shipment.CustomerId.
///   role → uno por rol. Se llama "role" porque la API valida con RoleClaimType = "role".
///   jti  → Id único del token (permitiría revocarlo o detectar reutilización en el futuro).
///   iat / nbf / exp → se rellenan a partir de IssuedAt, NotBefore y Expires.
/// El payload va codificado en Base64, NO cifrado: nunca meter datos sensibles en un claim.
/// </summary>
internal sealed class JwtTokenGenerator(IOptions<JwtOptions> options, TimeProvider timeProvider) : ITokenGenerator
{
    private readonly JsonWebTokenHandler _handler = new();

    public AccessToken Generate(VerifiedUser user)
    {
        var jwt = options.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var lifetime = TimeSpan.FromMinutes(jwt.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };
        claims.AddRange(user.Roles.Select(role => new Claim("role", role)));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = now.Add(lifetime),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                SecurityAlgorithms.HmacSha256),
        };

        return new AccessToken(_handler.CreateToken(descriptor), (int)lifetime.TotalSeconds);
    }
}
