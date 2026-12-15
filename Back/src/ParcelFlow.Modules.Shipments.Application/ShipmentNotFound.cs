using ParcelFlow.BuildingBlocks.Application.Exceptions;

namespace ParcelFlow.Modules.Shipments.Application;

/// <summary>
/// Un solo sitio para el 404 de un envío. Se lanza igual si no existe y si es de otro cliente
/// (ver <see cref="ShipmentAccess"/>): el mensaje nunca debe delatar cuál de los dos casos es.
/// </summary>
internal static class ShipmentNotFound
{
    public static NotFoundException For(Guid shipmentId) =>
        new("shipment.not_found", $"No existe un envío con Id '{shipmentId}'.");

    public static NotFoundException ForTrackingNumber(string trackingNumber) =>
        new("shipment.not_found", $"No existe un envío con número de guía '{trackingNumber}'.");
}
