using ParcelFlow.BuildingBlocks.Application.Exceptions;
using ParcelFlow.Modules.Shipments.Application.GetShipmentById;

namespace ParcelFlow.Modules.Shipments.UnitTests.Application;

public class GetShipmentByIdHandlerTests
{
    private readonly FakeShipmentRepository _repository = new();
    private GetShipmentByIdHandler CreateHandler() => new(_repository);

    [Fact]
    public async Task Returns_the_shipment_as_dto()
    {
        var shipment = TestData.Shipment();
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
}