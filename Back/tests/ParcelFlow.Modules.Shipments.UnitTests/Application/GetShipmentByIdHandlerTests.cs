using ParcelFlow.BuildingBlocks.Application.Exceptions;
using ParcelFlow.BuildingBlocks.Application.Security;
using ParcelFlow.Modules.Shipments.Application.GetShipmentById;

namespace ParcelFlow.Modules.Shipments.UnitTests.Application;

public class GetShipmentByIdHandlerTests
{
    private readonly FakeShipmentRepository _repository = new();
    private readonly FakeCurrentUser _currentUser = new();
    private GetShipmentByIdHandler CreateHandler() => new(_repository, _currentUser);

    [Fact]
    public async Task Returns_the_shipment_as_dto()
    {
        var shipment = TestData.Shipment(_currentUser.UserId);
        _repository.Add(shipment);
        var dto = await CreateHandler().Handle(
            new GetShipmentByIdQuery(shipment.Id), CancellationToken.None);
        Assert.Equal(shipment.Id, dto.Id);
        Assert.Equal("Registered", dto.Status);
        Assert.Equal("Guadalajara", dto.Recipient.Address.City);
        Assert.Equal(shipment.Cost.Amount, dto.Cost);
    }

    [Fact]
    public async Task Unknown_id_throws_NotFound()
    {
        var unknown = Guid.NewGuid();
        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateHandler().Handle(new GetShipmentByIdQuery(unknown), CancellationToken.None));
    }

    [Fact]
    public async Task Another_customers_shipment_looks_exactly_like_an_unknown_one()
    {
        var othersShipment = TestData.Shipment(customerId: Guid.NewGuid());
        _repository.Add(othersShipment);

        var others = await Assert.ThrowsAsync<NotFoundException>(
            () => CreateHandler().Handle(new GetShipmentByIdQuery(othersShipment.Id), CancellationToken.None));

        // Lo que devolvería si ese Id NO existiera: mismo code y mismo mensaje, indistinguibles.
        _repository.Shipments.Clear();
        var unknown = await Assert.ThrowsAsync<NotFoundException>(
            () => CreateHandler().Handle(new GetShipmentByIdQuery(othersShipment.Id), CancellationToken.None));

        Assert.Equal(unknown.Code, others.Code);
        Assert.Equal(unknown.Message, others.Message);
    }

    [Fact]
    public async Task Admin_can_read_any_customers_shipment()
    {
        var othersShipment = TestData.Shipment(customerId: Guid.NewGuid());
        _repository.Add(othersShipment);
        _currentUser.UserRoles = [Roles.Admin];

        var dto = await CreateHandler().Handle(new GetShipmentByIdQuery(othersShipment.Id), CancellationToken.None);

        Assert.Equal(othersShipment.Id, dto.Id);
    }
}
