using ParcelFlow.BuildingBlocks.Application.Messaging;
using ParcelFlow.BuildingBlocks.Application.Security;
using ParcelFlow.Modules.Shipments.Application.Abstractions;
using ParcelFlow.Modules.Shipments.Application.GetShipmentByTrackingNumber;

namespace ParcelFlow.Modules.Shipments.Application.GetShipmentById;

internal sealed class GetShipmentByIdHandler(IShipmentRepository repository, ICurrentUser currentUser)
    : IQueryHandler<GetShipmentByIdQuery, ShipmentDto>
{
    public async Task<ShipmentDto> Handle(
        GetShipmentByIdQuery query,
        CancellationToken cancellationToken)
    {
        var shipment = await repository.GetByIdAsync(query.ShipmentId, cancellationToken);

        // Ajeno = mismo 404 que inexistente (ver ShipmentAccess).
        if (shipment is null || !currentUser.CanAccess(shipment))
            throw ShipmentNotFound.For(query.ShipmentId);

        return shipment.ToDto();
    }
}