using Microsoft.EntityFrameworkCore;
using ParcelFlow.Modules.Deliveries.Infrastructure.Persistence;
using ParcelFlow.Modules.Shipments.Infrastructure.Persistence;
using ParcelFlow.Modules.Tracking.Infrastructure.Persistence;
using ParcelFlow.Modules.Users.Infrastructure.Persistence;

namespace ParcelFlow.Api.IntegrationTests;

/// <summary>
/// Fábricas que solo usa "dotnet ef": sin fallback en código, exigen PARCELFLOW_DB.
/// No necesitan Docker, crear el DbContext no abre ninguna conexión.
/// Todos los tests están en esta clase porque cambian una variable de entorno del proceso,
/// y xUnit ejecuta en serie los tests de una misma clase.
/// </summary>
public sealed class DesignTimeFactoryTests : IDisposable
{
    private const string Variable = "PARCELFLOW_DB";
    private const string FakeConnectionString = "Host=localhost;Database=design_time_test";

    private readonly string? _original = Environment.GetEnvironmentVariable(Variable);

    public static TheoryData<string> Modules => ["Shipments", "Deliveries", "Tracking", "Users"];

    private static DbContext Create(string module) => module switch
    {
        "Shipments" => new ShipmentsDbContextFactory().CreateDbContext([]),
        "Deliveries" => new DeliveriesDbContextFactory().CreateDbContext([]),
        "Tracking" => new TrackingDbContextFactory().CreateDbContext([]),
        "Users" => new UsersDbContextFactory().CreateDbContext([]),
        _ => throw new ArgumentOutOfRangeException(nameof(module), module, null)
    };

    [Theory]
    [MemberData(nameof(Modules))]
    public void Uses_the_connection_string_from_the_environment_variable(string module)
    {
        Environment.SetEnvironmentVariable(Variable, FakeConnectionString);

        using var context = Create(module);

        Assert.Equal(FakeConnectionString, context.Database.GetConnectionString());
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Throws_a_clear_error_when_the_variable_is_missing(string module)
    {
        Environment.SetEnvironmentVariable(Variable, null);

        var error = Assert.Throws<InvalidOperationException>(() => Create(module));

        Assert.Contains(Variable, error.Message);
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Throws_when_the_variable_is_blank(string module)
    {
        Environment.SetEnvironmentVariable(Variable, "   ");

        Assert.Throws<InvalidOperationException>(() => Create(module));
    }

    public void Dispose() => Environment.SetEnvironmentVariable(Variable, _original);
}
