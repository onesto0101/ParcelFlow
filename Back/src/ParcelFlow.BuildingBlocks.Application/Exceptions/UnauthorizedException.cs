namespace ParcelFlow.BuildingBlocks.Application.Exceptions;

/// <summary>
/// Se lanza cuando no se puede comprobar QUIÉN eres (ej. login con credenciales incorrectas).
/// La API la convierte en HTTP 401.
///
/// Ojo: 401 = "no sé quién eres"; 403 = "sé quién eres pero no puedes". Esta es solo la primera.
/// </summary>
public sealed class UnauthorizedException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
