using System.Net;
using System.Net.Http.Json;
using ParcelFlow.BuildingBlocks.Application.Security;

namespace ParcelFlow.Api.IntegrationTests;

/// <summary>
/// Quién puede llamar a qué (políticas, FallbackPolicy, AllowAnonymous).
///   401 = no sé quién eres (sin token).  403 = sé quién eres, pero tu rol no puede hacer esto.
/// Lo de "este envío es tuyo" (filtro de propietario) no se prueba aquí: va en los handlers.
/// </summary>
public class AuthorizationTests(ParcelFlowApiFactory factory) : IClassFixture<ParcelFlowApiFactory>
{
    private readonly HttpClient _anonymous = factory.CreateClient();

    [Theory]
    [InlineData("GET", "/api/shipments")]
    [InlineData("POST", "/api/shipments")]
    [InlineData("GET", "/api/shipments/tracking/PF2222222222")] // lleva datos personales: nunca anónimo
    [InlineData("GET", "/api/dashboard")]
    [InlineData("GET", "/api/deliveries")]
    [InlineData("POST", "/api/tracking/PF2222222222/events")]
    public async Task Anonymous_requests_to_protected_endpoints_get_401(string method, string url)
    {
        var response = await _anonymous.SendAsync(new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = method == "POST" ? JsonContent.Create(new { }) : null,
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/dashboard")]
    [InlineData("GET", "/api/deliveries")]
    [InlineData("POST", "/api/tracking/PF2222222222/events")]
    public async Task Customer_gets_403_on_admin_only_endpoints(string method, string url)
    {
        var customer = await factory.CreateClientAsAsync(Roles.Customer);

        var response = await customer.SendAsync(new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = method == "POST" ? JsonContent.Create(new { }) : null,
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_can_read_the_dashboard()
    {
        var admin = await factory.CreateClientAsAsync(Roles.Admin);

        var response = await admin.GetAsync("/api/dashboard");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Customer_can_create_a_shipment()
    {
        var customer = await factory.CreateClientAsAsync(Roles.Customer);

        var response = await customer.PostAsJsonAsync("/api/shipments", ApiTestHelpers.ShipmentRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Health_and_public_tracking_stay_anonymous()
    {
        var health = await _anonymous.GetAsync("/health");
        var tracking = await _anonymous.GetAsync("/api/tracking/PF2222222222");

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);   // si fuera 401, Render daría el deploy por fallido
        Assert.Equal(HttpStatusCode.NotFound, tracking.StatusCode); // 404 = llegó al handler, no lo frenó la autorización
    }

    [Fact]
    public async Task Invalid_token_gets_401()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "esto.no.es-un-jwt");

        var response = await client.GetAsync("/api/shipments");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
