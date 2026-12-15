using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ParcelFlow.BuildingBlocks.Application.Security;
using ParcelFlow.Modules.Users.Infrastructure;
using ParcelFlow.Modules.Users.Infrastructure.Persistence;
using ParcelFlow.Modules.Users.Infrastructure.Seeding;

namespace ParcelFlow.Api.IntegrationTests;

/// <summary>
/// Seed de usuarios contra Postgres real. La API ya lo ejecutó al arrancar (ParcelFlowApiFactory
/// le pasa las contraseñas); aquí se comprueba el resultado y que volver a ejecutarlo es seguro.
/// </summary>
public class UsersSeedTests(ParcelFlowApiFactory factory) : IClassFixture<ParcelFlowApiFactory>
{
    [Fact]
    public async Task Startup_creates_both_users_with_fixed_ids_and_roles()
    {
        _ = factory.Server; // fuerza el arranque (migraciones + seed)
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        var customer = await users.FindByIdAsync(UsersSeeder.CustomerId.ToString());
        var admin = await users.FindByIdAsync(UsersSeeder.AdminId.ToString());

        Assert.NotNull(customer);
        Assert.NotNull(admin);
        Assert.True(await users.IsInRoleAsync(customer, Roles.Customer));
        Assert.True(await users.IsInRoleAsync(admin, Roles.Admin));
        Assert.True(await users.CheckPasswordAsync(admin, factory.AdminPassword));
    }

    [Fact]
    public async Task Running_the_seed_again_does_not_fail_or_duplicate_users()
    {
        _ = factory.Server;

        await factory.Services.SeedUsersAsync();

        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        Assert.Equal(2, users.Users.Count());
    }

    [Fact]
    public async Task Seed_restores_a_missing_role_on_an_existing_user()
    {
        _ = factory.Server;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            // Simula un arranque anterior que creó el usuario pero falló al asignar el rol.
            var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var customer = await users.FindByIdAsync(UsersSeeder.CustomerId.ToString());
            await users.RemoveFromRoleAsync(customer!, Roles.Customer);
        }

        await factory.Services.SeedUsersAsync();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var customer = await users.FindByIdAsync(UsersSeeder.CustomerId.ToString());
            Assert.True(await users.IsInRoleAsync(customer!, Roles.Customer));
        }
    }
}
