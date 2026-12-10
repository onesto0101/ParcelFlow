using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace ParcelFlow.Api.IntegrationTests;

/// <summary>
/// Arranca la API COMPLETA en memoria (WebApplicationFactory) contra un Postgres real en Docker.
/// Es lo más parecido a producción que hay en un test: mismo Program.cs, mismo pipeline,
/// mismos módulos, misma base de datos. Solo cambia la cadena de conexión.
///
/// No abre ningún puerto: CreateClient() da un HttpClient que habla con la API en memoria.
/// </summary>
public sealed class ParcelFlowApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string FrontendOrigin = "http://localhost:5173";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Entorno Development → Program.cs aplica las migraciones al arrancar.
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:ParcelFlow", _postgres.GetConnectionString());
        builder.UseSetting("Cors:AllowedOrigins:0", FrontendOrigin);

        // Clave JWT aleatoria por ejecución: sin ella la API no arranca (ValidateOnStart).
        // No es un secreto que haya que guardar: los tokens solo viven lo que dura el test,
        // así que no hace falta ningún GitHub Secret y funciona igual en PRs desde forks.
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

        // Contraseñas del seed generadas por ejecución (sin literales en el repo). Los emails vienen
        // de appsettings.json. Públicas para que los tests de login puedan usarlas.
        builder.UseSetting("Seed:CustomerPassword", CustomerPassword);
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
    }

    // "Aa1!" garantiza la política por defecto de Identity (mayúscula, minúscula, dígito, símbolo).
    public string CustomerPassword { get; } = $"Aa1!{Guid.NewGuid():N}";
    public string AdminPassword { get; } = $"Aa1!{Guid.NewGuid():N}";

    // El contenedor tiene que estar arriba ANTES de que se cree la API (que migra al arrancar).
    public Task InitializeAsync() => _postgres.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
