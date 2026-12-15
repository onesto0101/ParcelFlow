using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ParcelFlow.BuildingBlocks.Application.Security;

namespace ParcelFlow.Api.IntegrationTests;

/// <summary>
/// Filtro de propietario (IDOR) de punta a punta: un Customer no puede ver, buscar ni cancelar
/// un envío que no es suyo, aunque conozca su Id o su guía. El Admin sí ve los de todos.
///
/// El seed solo tiene un Customer, así que el envío "de otro" lo crea el Admin (queda a su nombre).
/// </summary>
public class OwnershipTests(ParcelFlowApiFactory factory) : IClassFixture<ParcelFlowApiFactory>, IAsyncLifetime
{
    private HttpClient _customer = null!;
    private HttpClient _admin = null!;

    public async Task InitializeAsync()
    {
        _customer = await factory.CreateClientAsAsync(Roles.Customer);
        _admin = await factory.CreateClientAsAsync(Roles.Admin);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Customer_cannot_read_find_or_cancel_someone_elses_shipment()
    {
        var name = $"Ajeno {Guid.NewGuid():N}"[..20];
        var (id, trackingNumber) = await _admin.CreateShipmentAsync(name);

        var byId = await _customer.GetAsync($"/api/shipments/{id}");
        var byTracking = await _customer.GetAsync($"/api/shipments/tracking/{trackingNumber}");
        var cancel = await _customer.PostAsJsonAsync($"/api/shipments/{id}/cancel", new { reason = "No es mío" });
        var list = await _customer.GetJsonAsync($"/api/shipments?search={name}");

        Assert.Equal(HttpStatusCode.NotFound, byId.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, byTracking.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, cancel.StatusCode);
        Assert.Equal(0, list.GetProperty("totalCount").GetInt32()); // el listado da 200, simplemente no aparece

        // Y de verdad no se canceló.
        var stillRegistered = await _admin.GetJsonAsync($"/api/shipments/{id}");
        Assert.Equal("Registered", stillRegistered.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Someone_elses_shipment_gets_the_same_404_body_as_one_that_does_not_exist()
    {
        var (id, _) = await _admin.CreateShipmentAsync();

        var others = await _customer.GetAsync($"/api/shipments/{id}");
        var missing = await _admin.GetAsync($"/api/shipments/{Guid.NewGuid()}");

        var othersCode = (await others.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();
        var missingCode = (await missing.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();
        Assert.Equal(missingCode, othersCode);
    }

    [Fact]
    public async Task Admin_sees_the_customers_shipments()
    {
        var name = $"Propio {Guid.NewGuid():N}"[..20];
        var (id, _) = await _customer.CreateShipmentAsync(name);

        var byId = await _admin.GetAsync($"/api/shipments/{id}");
        var list = await _admin.GetJsonAsync($"/api/shipments?search={name}");

        Assert.Equal(HttpStatusCode.OK, byId.StatusCode);
        Assert.Equal(1, list.GetProperty("totalCount").GetInt32());
    }
}
