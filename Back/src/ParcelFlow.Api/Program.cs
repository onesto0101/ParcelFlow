using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ParcelFlow.Api.Endpoints;
using ParcelFlow.Api.ErrorHandling;
using ParcelFlow.Api.Security;
using ParcelFlow.BuildingBlocks.Application.Security;
using ParcelFlow.BuildingBlocks.Infrastructure.Security;
using ParcelFlow.Modules.Deliveries.Application;
using ParcelFlow.Modules.Deliveries.Infrastructure;
using ParcelFlow.Modules.Shipments.Application;
using ParcelFlow.Modules.Shipments.Infrastructure;
using ParcelFlow.Modules.Tracking.Application;
using ParcelFlow.Modules.Tracking.Infrastructure;
using ParcelFlow.Modules.Users.Application;
using ParcelFlow.Modules.Users.Infrastructure;
using ParcelFlow.Modules.Users.Infrastructure.Authentication;


// ───────────────────────── 1. Registro de servicios (qué existe) ─────────────────────────
var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("ParcelFlow")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'ConnectionStrings:ParcelFlow'.");

// El reloj real. Los handlers piden TimeProvider; en los tests se cambia por FakeTimeProvider.
builder.Services.AddSingleton(TimeProvider.System);

// Interruptor de autenticación. Si falta la variable vale true (fail-closed): olvidarla deja la
// API cerrada, nunca abierta. Render lo pone a false hasta que el front tenga login (fase 6).
var enforceAuth = builder.Configuration.GetValue("Auth:Enforce", defaultValue: true);

// Usuario actual: el del JWT (Scoped, uno por petición) o, con el interruptor apagado, el usuario
// fijo de la fase 2 (siempre Customer, nunca Admin). Los handlers solo ven ICurrentUser.
if (enforceAuth)
{
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, JwtCurrentUser>();
}
else
{
    builder.Services.AddSingleton<ICurrentUser, FixedCurrentUser>();
}

// Módulos: la API no conoce handlers, repositorios ni DbContext; solo "enchufa" cada módulo.
// Los tres comparten la misma base de datos (cada uno en su schema) y se hablan solo por eventos.
builder.Services
    .AddShipmentsApplication()
    .AddShipmentsInfrastructure(connectionString)
    .AddTrackingApplication()
    .AddTrackingInfrastructure(connectionString)
    .AddDeliveriesApplication()
    .AddDeliveriesInfrastructure(connectionString)
    .AddUsersApplication()
    .AddUsersInfrastructure(connectionString);

// Autenticación JWT: en cada petición se valida la firma (HS256), quién lo emitió (iss),
// para quién es (aud) y que no haya caducado (exp). Los valores salen de JwtOptions, que el
// módulo Users ya registró y valida al arrancar: emisor y validador usan la MISMA configuración.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;
        bearer.MapInboundClaims = false; // conserva "sub" y "role" tal cual, sin renombrarlos a URIs de Microsoft
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            // Emisor y validador son el mismo proceso (mismo reloj): no hace falta margen.
            ClockSkew = TimeSpan.Zero,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            // Con MapInboundClaims = false hay que decir qué claims son el nombre y el rol;
            // si no, User.IsInRole / RequireRole buscarían el URI largo de Microsoft y nunca acertarían.
            NameClaimType = "sub",
            RoleClaimType = "role",
        };
    });
// Una política por acción; qué exige cada una depende del interruptor (ver Policies).
builder.Services.AddAuthorization(options => Policies.Configure(options, enforceAuth));

// Errores → respuestas ProblemDetails (RFC 9457), el formato estándar de error en HTTP.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionToProblemDetailsHandler>();

// Documento OpenAPI (/openapi/v1.json): describe la API; el front podrá generar tipos a partir de él.
builder.Services.AddOpenApi();

// Endpoint /health: el hosting (Render) lo consulta para saber si la API está viva.
builder.Services.AddHealthChecks();

// CORS: el navegador bloquea llamadas desde otro origen (el front en localhost:5173)
// salvo que la API diga explícitamente "este origen tiene permiso".
const string FrontendCorsPolicy = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

// ───────────────────────── 2. Pipeline HTTP (qué pasa con cada petición) ─────────────────────────
var app = builder.Build();

// El orden importa: el manejador de excepciones va primero para "envolver" todo lo demás.
app.UseExceptionHandler();
app.UseCors(FrontendCorsPolicy);

// Primero "¿quién eres?" (lee y valida el token), después "¿puedes?" (políticas, fase 4).
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Crea/actualiza las tablas al arrancar. Siempre en desarrollo; en producción solo si se activa
// con la variable Database__MigrateOnStartup=true (útil para un demo con una sola instancia).
// En un sistema real las migraciones se aplican aparte, de forma controlada, antes de desplegar.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateShipmentsDatabaseAsync();
    await app.Services.MigrateTrackingDatabaseAsync();
    await app.Services.MigrateDeliveriesDatabaseAsync();
    await app.Services.MigrateUsersDatabaseAsync();
    await app.Services.SeedUsersAsync(); // después de migrar: necesita las tablas de Identity
}

// Anónimo: Render lo consulta sin token; con la FallbackPolicy daría 401 y Render daría el deploy por fallido.
app.MapHealthChecks("/health").AllowAnonymous();
app.MapShipmentEndpoints();
app.MapTrackingEndpoints();
app.MapDeliveryEndpoints();
app.MapDashboardEndpoints();
app.MapAuthEndpoints();

app.Run();
