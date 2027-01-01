using Microsoft.Extensions.DependencyInjection;

namespace HomeAutomation.apps.Area.LivingRoom;

public static class LivingRoomServiceCollectionExtensions
{
    public static IServiceCollection AddLivingRoomServices(this IServiceCollection services)
    {
        return services.AddTransient<LivingRoomEntities>();
    }
}
