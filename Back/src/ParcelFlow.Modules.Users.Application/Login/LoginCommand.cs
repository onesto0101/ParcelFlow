using ParcelFlow.BuildingBlocks.Application.Messaging;

namespace ParcelFlow.Modules.Users.Application.Login;

/// <summary>
/// Pide un access token a cambio de email + contraseña. El cuerpo JSON de POST /api/auth/login
/// se convierte directamente en este comando.
/// </summary>
public sealed record LoginCommand(string Email, string Password) : ICommand<LoginResult>;

/// <summary>
/// Respuesta del login.
/// - ExpiresIn en SEGUNDOS (relativo, como OAuth2) y no una fecha absoluta: el front calcula la
///   caducidad con su propio reloj, así un reloj adelantado o atrasado no la distorsiona.
///   La última palabra la tiene el servidor (ClockSkew = 0): si el token caducó, responde 401.
/// - TokenType "Bearer": cómo enviarlo, en la cabecera Authorization: Bearer {accessToken}.
/// </summary>
public sealed record LoginResult(string AccessToken, string TokenType, int ExpiresIn);
