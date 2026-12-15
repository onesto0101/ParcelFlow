using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using ParcelFlow.BuildingBlocks.Application.Security;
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

        // Los tests prueban la seguridad REAL (la de la fase 6), no el modo transición:
        // appsettings.Development.json lo apaga para trabajar en local, aquí se vuelve a encender.
        builder.UseSetting("Auth:Enforce", "true");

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

    public const string CustomerEmail = "cliente@example.com";
    public const string AdminEmail = "admin@example.com";

    /// <summary>
    /// HttpClient con el token de un usuario del seed, obtenido por el login REAL (no un token
    /// fabricado a mano): así el test recorre la misma cadena que producción (login → firma → validación).
    /// </summary>
    public async Task<HttpClient> CreateClientAsAsync(string role)
    {
        var (email, password) = role == Roles.Admin
            ? (AdminEmail, AdminPassword)
            : (CustomerEmail, CustomerPassword);

        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return client;
    }

    // El contenedor tiene que estar arriba ANTES de que se cree la API (que migra al arrancar).
    public Task InitializeAsync() => _postgres.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
