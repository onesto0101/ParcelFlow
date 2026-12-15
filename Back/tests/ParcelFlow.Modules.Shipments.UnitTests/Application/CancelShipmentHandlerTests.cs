using Microsoft.Extensions.Time.Testing;
using ParcelFlow.BuildingBlocks.Application.Exceptions;
using ParcelFlow.BuildingBlocks.Application.Security;
using ParcelFlow.BuildingBlocks.Domain;
using ParcelFlow.Modules.Shipments.Application.CancelShipment;
using ParcelFlow.Modules.Shipments.Domain;

namespace ParcelFlow.Modules.Shipments.UnitTests.Application;

public class CancelShipmentHandlerTests
{
    private readonly FakeShipmentRepository _repository = new();
    private readonly FakeShipmentsUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(TestData.Now));

    private readonly FakeCurrentUser _currentUser = new();

    private CancelShipmentHandler CreateHandler() => new(_repository, _unitOfWork, _time, _currentUser);

    private Shipment ExistingShipment()
    {
        var shipment = TestData.Shipment(_currentUser.UserId);
        _repository.Add(shipment);
        return shipment;
    }

    [Fact]
    public async Task Cancels_and_saves()
    {
        var shipment = ExistingShipment();
        _time.Advance(TimeSpan.FromHours(2));

        await CreateHandler().Handle(new CancelShipmentCommand(shipment.Id, "Cliente se arrepintió"), CancellationToken.None);

        Assert.Equal(ShipmentStatus.Cancelled, shipment.Status);
        Assert.Equal(TestData.Now.AddHours(2), shipment.CancelledAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Unknown_id_throws_NotFound()
    {
        var ex = await Assert.ThrowsAsync<NotFoundException>(
            () => CreateHandler().Handle(new CancelShipmentCommand(Guid.NewGuid(), "x"), CancellationToken.None));

        Assert.Equal("shipment.not_found", ex.Code);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Another_customers_shipment_is_not_found_and_not_cancelled()
    {
        var othersShipment = TestData.Shipment(customerId: Guid.NewGuid());
        _repository.Add(othersShipment);

        var ex = await Assert.ThrowsAsync<NotFoundException>(
            () => CreateHandler().Handle(new CancelShipmentCommand(othersShipment.Id, "x"), CancellationToken.None));

        Assert.Equal("shipment.not_found", ex.Code);
        Assert.Equal(ShipmentStatus.Registered, othersShipment.Status);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Admin_can_cancel_any_customers_shipment()
    {
        var othersShipment = TestData.Shipment(customerId: Guid.NewGuid());
        _repository.Add(othersShipment);
        _currentUser.UserRoles = [Roles.Admin];

        await CreateHandler().Handle(new CancelShipmentCommand(othersShipment.Id, "x"), CancellationToken.None);

        Assert.Equal(ShipmentStatus.Cancelled, othersShipment.Status);
    }

    [Fact]
    public async Task Domain_rule_violation_bubbles_up_and_nothing_is_saved()
    {
        var shipment = ExistingShipment();
        shipment.Cancel("primera vez", TestData.Now);

        var ex = await Assert.ThrowsAsync<DomainException>(
            () => CreateHandler().Handle(new CancelShipmentCommand(shipment.Id, "segunda vez"), CancellationToken.None));

        Assert.Equal("shipment.already_cancelled", ex.Code);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }
}
