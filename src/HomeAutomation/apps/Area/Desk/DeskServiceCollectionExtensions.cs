using HomeAutomation.apps.Area.Desk.Devices;
using Microsoft.Extensions.DependencyInjection;

namespace HomeAutomation.apps.Area.Desk;

public static class DeskServiceCollectionExtensions
{
    public static IServiceCollection AddDeskServices(this IServiceCollection services)
    {
        return services
            .AddTransient<MotionSensor>()
            .AddTransient<DeskEntities>()
            .AddTransient<ILgDisplay, LgDisplay>()
            .AddTransient<IDesktop, Desktop>();
    }
}
