using HomeAutomation.apps.Area.LivingRoom.Devices;
using Microsoft.Extensions.DependencyInjection;

namespace HomeAutomation.apps.Area.LivingRoom;

public static class LivingRoomServiceCollectionExtensions
{
    public static IServiceCollection AddLivingRoomServices(this IServiceCollection services)
    {
        return services
            .AddTransient<MotionSensor>()
            .AddTransient<LivingRoomEntities>()
            .AddTransient<ITclDisplay, TclDisplay>();
    }
}
