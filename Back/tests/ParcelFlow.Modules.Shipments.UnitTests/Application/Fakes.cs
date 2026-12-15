using ParcelFlow.BuildingBlocks.Application.Paging;
using ParcelFlow.BuildingBlocks.Application.Security;
using ParcelFlow.Modules.Shipments.Application.Abstractions;
using ParcelFlow.Modules.Shipments.Application.CreateShipment;
using ParcelFlow.Modules.Shipments.Application.GetShipments;
using ParcelFlow.Modules.Shipments.Application.GetShipmentStats;
using ParcelFlow.Modules.Shipments.Domain;

namespace ParcelFlow.Modules.Shipments.UnitTests.Application;

/// <summary>
/// Repositorio falso en memoria: una simple lista. Permite probar los handlers
/// sin base de datos (rápido y sin Docker). Se cambiará por EF Core en Infrastructure.
/// </summary>
internal sealed class FakeShipmentRepository : IShipmentRepository
{
    public List<Shipment> Shipments { get; } = [];

    public Task<Shipment?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Shipments.SingleOrDefault(s => s.Id == id));

    public Task<Shipment?> GetByTrackingNumberAsync(TrackingNumber trackingNumber, CancellationToken cancellationToken) =>
        Task.FromResult(Shipments.SingleOrDefault(s => s.TrackingNumber == trackingNumber));

    public void Add(Shipment shipment) => Shipments.Add(shipment);
}

/// <summary>
/// Unit of work falso: solo cuenta cuántas veces se guardó. Así un test puede comprobar
/// "se guardó exactamente una vez" o "no se guardó nada porque falló la validación".
/// </summary>
internal sealed class FakeShipmentsUnitOfWork : IShipmentsUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}

/// <summary>
/// Consultas falsas: no devuelven datos reales, solo recuerdan con qué argumentos se las llamó.
/// Así un test comprueba lo que hace el HANDLER (validar y normalizar), no el SQL.
/// </summary>
internal sealed class FakeShipmentQueries : IShipmentQueries
{
    public (Guid? CustomerId, ShipmentStatus? Status, string? Search, PageRequest Page)? LastList { get; private set; }

    public Task<PagedResult<ShipmentSummaryDto>> ListAsync(
        Guid? customerId, ShipmentStatus? status, string? search, PageRequest page, CancellationToken cancellationToken)
    {
        LastList = (customerId, status, search, page);
        return Task.FromResult(new PagedResult<ShipmentSummaryDto>([], page.Page, page.PageSize, 0));
    }

    public Task<ShipmentStatsDto> GetStatsAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new ShipmentStatsDto(0, 0, 0, 0));
}

internal static class CommandData
{
    public static ContactInput Contact(string name = "Ana López", string city = "Monterrey") =>
        new(name, "81 1234 5678", new AddressInput("Av. Constitución 100", city, "Nuevo León", "64000", "MX"));

    public static CreateShipmentCommand CreateShipment(decimal weightKg = 5m) =>
        new(Contact("Ana López", "Monterrey"), Contact("Luis Pérez", "Guadalajara"), weightKg, 30m, 20m, 10m);
}

/// <summary>
/// Doble de prueba de ICurrentUser para pruebas unitarias y de cableado de DI; expone set en UserId para 
/// cambiar el usuario autenticado por prueba sin depender de un contexto HTTP ni de un ID fijo de producción.
/// Por defecto es Customer; un test que necesite Admin lo cambia con UserRoles = [Roles.Admin].
/// </summary>
internal sealed class FakeCurrentUser : ICurrentUser
{
    public Guid UserId { get; set; } = Guid.Parse("11111111-1111-1111-1111-111111111111");

    // "UserRoles" y no "Roles" para no chocar con la clase Roles.
    public IReadOnlyCollection<string> UserRoles { get; set; } = [Roles.Customer];

    public bool IsInRole(string role) => UserRoles.Contains(role);
}
