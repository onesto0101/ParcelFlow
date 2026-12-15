using ParcelFlow.BuildingBlocks.Application.Messaging;
using ParcelFlow.BuildingBlocks.Application.Security;
using ParcelFlow.Modules.Shipments.Application.Abstractions;

namespace ParcelFlow.Modules.Shipments.Application.CancelShipment;

/// <summary>
/// Patrón típico de un comando sobre un aggregate existente:
///   cargar → comprobar que es suyo → llamar a un método del dominio → guardar.
/// Las reglas ("no se puede cancelar un envío entregado") están en Shipment.Cancel, no aquí.
/// </summary>
internal sealed class CancelShipmentHandler(
    IShipmentRepository repository,
    IShipmentsUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ICurrentUser currentUser) : ICommandHandler<CancelShipmentCommand, Unit>
{
    public async Task<Unit> Handle(CancelShipmentCommand command, CancellationToken cancellationToken)
    {
        var shipment = await repository.GetByIdAsync(command.ShipmentId, cancellationToken);

        // Ajeno = mismo 404 que inexistente, y ANTES de tocar el dominio: ni se cancela ni se revela su estado.
        if (shipment is null || !currentUser.CanAccess(shipment))
            throw ShipmentNotFound.For(command.ShipmentId);

        shipment.Cancel(command.Reason, timeProvider.GetUtcNow().UtcDateTime);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
