using ParcelFlow.BuildingBlocks.Application.Security;
using ParcelFlow.BuildingBlocks.Infrastructure.Security;

namespace ParcelFlow.BuildingBlocks.UnitTests.Security;

public sealed class FixedCurrentUserTests
{
    [Fact]
    public void Returns_the_fixed_id_used_by_the_migration()
    {
        // Arrange: literal intencional para detectar cambios accidentales respecto a la migración
        var expected = new Guid("7cd11434-436d-4dc3-93bf-beee4df5d6be");
        var sut = new FixedCurrentUser();

        // Act
        var userId = sut.UserId;

        // Assert
        Assert.Equal(expected, userId);
    }

    [Fact]
    public void Is_customer_and_never_admin()
    {
        // Arrange
        var sut = new FixedCurrentUser();

        // Act + Assert: con la autenticación apagada nadie debe obtener permisos de Admin
        Assert.True(sut.IsInRole(Roles.Customer));
        Assert.False(sut.IsInRole(Roles.Admin));
    }
}