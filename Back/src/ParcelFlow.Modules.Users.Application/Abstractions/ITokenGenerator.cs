namespace ParcelFlow.Modules.Users.Application.Abstractions;

/// <summary>
/// Emite el access token de un usuario ya verificado. Separado del validador porque depende
/// de otra cosa (la configuración JWT: clave, emisor, duración), no de la base de datos.
/// </summary>
public interface ITokenGenerator
{
    AccessToken Generate(VerifiedUser user);
}

/// <summary>El token firmado y cuántos segundos vive.</summary>
public sealed record AccessToken(string Value, int ExpiresInSeconds);
