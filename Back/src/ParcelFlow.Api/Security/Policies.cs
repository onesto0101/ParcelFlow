using Microsoft.AspNetCore.Authorization;
using ParcelFlow.BuildingBlocks.Application.Security;

namespace ParcelFlow.Api.Security;

/// <summary>
/// Políticas de autorización: una por ACCIÓN, no por rol. Los endpoints solo dicen qué acción
/// hacen (.RequireAuthorization(Policies.ShipmentsCancel)); qué roles pueden hacerla se decide
/// AQUÍ, en un único sitio. Dar una acción a un rol nuevo no toca ningún endpoint.
///
/// La política dice "puedes hacer esta acción", NO "este envío es tuyo": eso no lo sabe hasta
/// cargar el recurso, así que el filtro de propietario vive en los handlers (paso 5).
///
/// Interruptor Auth:Enforce (por defecto true, fail-closed):
///   true  → cada política exige su rol, y FallbackPolicy exige estar autenticado en cualquier
///           endpoint que no declare nada (deny by default: un endpoint nuevo nace cerrado).
///   false → todas las políticas dejan pasar y no hay FallbackPolicy: modo transición mientras el
///           front de Vercel no tenga login (fase 6). En la fase 6 se borra esta rama y nada más.
/// </summary>
internal static class Policies
{
    public const string ShipmentsRead = nameof(ShipmentsRead);
    public const string ShipmentsCreate = nameof(ShipmentsCreate);
    public const string ShipmentsCancel = nameof(ShipmentsCancel);
    public const string DeliveriesRead = nameof(DeliveriesRead);
    public const string DeliveriesManage = nameof(DeliveriesManage);
    public const string TrackingWrite = nameof(TrackingWrite);
    public const string DashboardRead = nameof(DashboardRead);

    // La tabla de permisos completa. Customer: sus envíos. Admin: todo lo operativo.
    private static readonly Dictionary<string, string[]> RolesByPolicy = new()
    {
        [ShipmentsRead] = [Roles.Customer, Roles.Admin],
        [ShipmentsCreate] = [Roles.Customer, Roles.Admin],
        [ShipmentsCancel] = [Roles.Customer, Roles.Admin],
        [DeliveriesRead] = [Roles.Admin],
        [DeliveriesManage] = [Roles.Admin],
        [TrackingWrite] = [Roles.Admin],
        [DashboardRead] = [Roles.Admin],
    };

    public static void Configure(AuthorizationOptions options, bool enforce)
    {
        foreach (var (policy, roles) in RolesByPolicy)
        {
            options.AddPolicy(policy, builder =>
            {
                if (enforce)
                    // Sin token → 401 (no sé quién eres). Con token pero sin el rol → 403 (sé quién eres, no puedes).
                    builder.RequireAuthenticatedUser().RequireRole(roles);
                else
                    builder.RequireAssertion(_ => true);
            });
        }

        if (enforce)
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    }
}
