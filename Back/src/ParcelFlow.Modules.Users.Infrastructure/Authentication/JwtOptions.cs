using System.ComponentModel.DataAnnotations;

namespace ParcelFlow.Modules.Users.Infrastructure.Authentication;

/// <summary>
/// Configuración del JWT (sección "Jwt"). La usan dos piezas que deben coincidir:
/// - quien EMITE el token (el generador de tokens de este módulo, paso 5),
/// - quien lo VALIDA en cada petición (AddJwtBearer en la API).
///
/// Se valida al ARRANCAR (ValidateOnStart en UsersInfrastructureModule): si falta la clave
/// o es demasiado corta, la API no arranca, en vez de fallar en el primer login.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Quién emite el token (claim "iss").</summary>
    [Required]
    public string Issuer { get; init; } = string.Empty;

    /// <summary>Para qué API es el token (claim "aud").</summary>
    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>
    /// Clave secreta de firma HS256. Nunca en appsettings ni en el repo:
    /// user-secrets en local, variable de entorno Jwt__SigningKey en Render,
    /// generada al azar en los tests. HS256 exige al menos 32 bytes (256 bits).
    /// </summary>
    [Required]
    [MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;

    /// <summary>Vida del access token, en minutos (claim "exp"). Corto a propósito.</summary>
    [Range(1, 60)]
    public int AccessTokenMinutes { get; init; } = 15;
}
