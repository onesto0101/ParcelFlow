using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using ParcelFlow.Api.Security;
using ParcelFlow.BuildingBlocks.Application.Security;

namespace ParcelFlow.Api.IntegrationTests.Security;

// No necesitan Docker ni la API arrancada: se construye el HttpContext a mano.
public sealed class JwtCurrentUserTests
{
    [Fact]
    public void Reads_user_id_from_sub_claim()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var sut = Create(new Claim("sub", userId.ToString()));

        // Act + Assert
        Assert.Equal(userId, sut.UserId);
    }

    [Fact]
    public void Reads_roles_from_role_claims()
    {
        // Arrange
        var sut = Create(new Claim("sub", Guid.NewGuid().ToString()), new Claim("role", Roles.Admin));

        // Act + Assert
        Assert.True(sut.IsInRole(Roles.Admin));
        Assert.False(sut.IsInRole(Roles.Customer));
    }

    [Fact]
    public void Can_be_built_in_an_anonymous_request_without_throwing()
    {
        // Act: el login y el tracking son anónimos; construirlo no debe romper la petición
        var exception = Record.Exception(() => Create());

        // Assert
        Assert.Null(exception);
    }

    [Theory]
    [InlineData(null)]              // sin "sub"
    [InlineData("no-es-un-guid")]   // "sub" corrupto
    [InlineData("00000000-0000-0000-0000-000000000000")] // Guid.Empty: nunca es un usuario
    public void Throws_when_sub_is_missing_or_invalid(string? sub)
    {
        // Arrange
        var sut = sub is null ? Create() : Create(new Claim("sub", sub));

        // Act + Assert: InvalidOperationException → 500 (bug nuestro), nunca 400 ni 401
        Assert.Throws<InvalidOperationException>(() => sut.UserId);
    }

    [Fact]
    public void Throws_when_there_is_no_http_request()
    {
        // Arrange: p. ej. usado desde un BackgroundService
        var sut = new JwtCurrentUser(new HttpContextAccessor());

        // Act + Assert
        Assert.Throws<InvalidOperationException>(() => sut.UserId);
    }

    // Mismo RoleClaimType que configura Program.cs en TokenValidationParameters.
    private static JwtCurrentUser Create(params Claim[] claims)
    {
        var identity = claims.Length == 0
            ? new ClaimsIdentity() // sin authenticationType = anónimo
            : new ClaimsIdentity(claims, "Bearer", nameType: "sub", roleType: "role");

        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
        };

        return new JwtCurrentUser(accessor);
    }
}
