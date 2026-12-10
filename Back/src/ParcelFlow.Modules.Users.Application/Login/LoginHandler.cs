using ParcelFlow.BuildingBlocks.Application.Exceptions;
using ParcelFlow.BuildingBlocks.Application.Messaging;
using ParcelFlow.Modules.Users.Application.Abstractions;

namespace ParcelFlow.Modules.Users.Application.Login;

/// <summary>
/// Orquesta el login, sin saber nada de Identity ni de JWT:
///   1. Datos vacíos → ArgumentException (400): es una petición mal formada, no un intento de login.
///   2. Credenciales incorrectas → UnauthorizedException (401), el MISMO error para email
///      inexistente y contraseña incorrecta (no revelar qué emails existen, OWASP A07).
///   3. Correctas → token firmado + segundos de vida.
/// </summary>
internal sealed class LoginHandler(
    ICredentialsValidator credentialsValidator,
    ITokenGenerator tokenGenerator) : ICommandHandler<LoginCommand, LoginResult>
{
    public async Task<LoginResult> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Email, nameof(command.Email));
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Password, nameof(command.Password));

        var user = await credentialsValidator.ValidateAsync(command.Email, command.Password, cancellationToken)
            ?? throw new UnauthorizedException("auth.invalid_credentials", "Email o contraseña incorrectos.");

        var token = tokenGenerator.Generate(user);

        return new LoginResult(token.Value, "Bearer", token.ExpiresInSeconds);
    }
}
