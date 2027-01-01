using HomeAutomation.apps.Area.Desk.Devices;
using Microsoft.Extensions.DependencyInjection;

namespace HomeAutomation.apps.Area.Desk;

public static class DeskServiceCollectionExtensions
{
    public static IServiceCollection AddDeskServices(this IServiceCollection services)
    {
        return services.AddTransient<DeskEntities>().AddTransient<IDesktop, Desktop>();
    }
}
