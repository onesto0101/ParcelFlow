using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using ParcelFlow.BuildingBlocks.Application.Security;
using ParcelFlow.Modules.Users.Infrastructure.Seeding;

namespace ParcelFlow.Api.IntegrationTests;

/// <summary>
/// POST /api/auth/login contra la API completa y Postgres real, con los usuarios del seed
/// (ParcelFlowApiFactory genera sus contraseñas; los emails vienen de appsettings.json).
/// </summary>
public class LoginTests(ParcelFlowApiFactory factory) : IClassFixture<ParcelFlowApiFactory>
{
    private const string AdminEmail = "admin@example.com";
    private const string CustomerEmail = "cliente@example.com";

    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new { email, password });

    [Fact]
    public async Task Valid_credentials_return_a_bearer_token_with_its_lifetime_in_seconds()
    {
        var response = await LoginAsync(AdminEmail, factory.AdminPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrEmpty(body.GetProperty("accessToken").GetString()));
        Assert.Equal("Bearer", body.GetProperty("tokenType").GetString());
        Assert.Equal(15 * 60, body.GetProperty("expiresIn").GetInt32());
    }

    [Fact]
    public async Task Token_passes_the_api_validation_and_carries_sub_and_role()
    {
        var response = await LoginAsync(CustomerEmail, factory.CustomerPassword);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("accessToken").GetString()!;

        // Los MISMOS parámetros con los que AddJwtBearer valida cada petición (firma, iss, aud, exp).
        var bearer = factory.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, bearer.TokenValidationParameters);

        Assert.True(result.IsValid, result.Exception?.Message);
        Assert.Equal(UsersSeeder.CustomerId.ToString(), result.ClaimsIdentity.Name); // NameClaimType = "sub"
        Assert.True(new System.Security.Claims.ClaimsPrincipal(result.ClaimsIdentity)
            .IsInRole(Roles.Customer)); // RoleClaimType = "role"
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_get_the_same_401()
    {
        var wrongPassword = await LoginAsync(AdminEmail, "Incorrecta-123");
        var unknownEmail = await LoginAsync("nadie@example.com", "Incorrecta-123");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);

        var first = await wrongPassword.Content.ReadFromJsonAsync<JsonElement>();
        var second = await unknownEmail.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("auth.invalid_credentials", first.GetProperty("code").GetString());
        Assert.Equal(first.GetProperty("code").GetString(), second.GetProperty("code").GetString());
        Assert.Equal(first.GetProperty("detail").GetString(), second.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Empty_password_is_a_bad_request_not_a_failed_login()
    {
        var response = await LoginAsync(AdminEmail, "");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
