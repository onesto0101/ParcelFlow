using Microsoft.Extensions.DependencyInjection;
using ParcelFlow.BuildingBlocks.Application.Messaging;

namespace ParcelFlow.Modules.Users.Application;

/// <summary>
/// Punto de registro del módulo (igual que ShipmentsApplicationModule).
/// La API solo llama a services.AddUsersApplication(); los handlers son internal.
/// </summary>
public static class UsersApplicationModule
{
    public static IServiceCollection AddUsersApplication(this IServiceCollection services)
    {
        services.AddMessaging();
        services.AddHandlersFromAssembly(typeof(UsersApplicationModule).Assembly);
        return services;
    }
}
