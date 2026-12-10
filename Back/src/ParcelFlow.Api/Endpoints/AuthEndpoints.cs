using Microsoft.AspNetCore.Http.HttpResults;
using ParcelFlow.BuildingBlocks.Application.Messaging;
using ParcelFlow.Modules.Users.Application.Login;

namespace ParcelFlow.Api.Endpoints;

/// <summary>
/// Endpoints de autenticación (módulo Users). Mismo estilo que ShipmentEndpoints:
/// leer la petición → mediator → código HTTP de éxito. Los errores los traduce
/// ExceptionToProblemDetailsHandler (400 datos vacíos, 401 credenciales incorrectas).
/// </summary>
public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        // AllowAnonymous explícito: cuando en la fase 4 se exija autenticación por defecto,
        // el login tiene que seguir abierto (si no, nadie podría conseguir su primer token).
        group.MapPost("/login", Login)
            .WithName("Login")
            .AllowAnonymous()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return app;
    }

    // POST /api/auth/login  { "email": "...", "password": "..." }  → 200 OK + LoginResult.
    // 200 y no 201: no se crea ningún recurso consultable por URL, se entrega un token.
    private static async Task<Ok<LoginResult>> Login(
        LoginCommand command,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await mediator.Send(command, cancellationToken));
}
