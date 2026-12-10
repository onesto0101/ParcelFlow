namespace ParcelFlow.Modules.Users.Application.Abstractions;

/// <summary>
/// Usuario cuya identidad YA se comprobó (email + contraseña correctos).
/// Es lo único que el login necesita saber para emitir el token: quién es (sub) y qué roles tiene.
/// No es la entidad User de Identity, que vive en Infrastructure: Application no la conoce.
/// </summary>
public sealed record VerifiedUser(Guid UserId, IReadOnlyCollection<string> Roles);
