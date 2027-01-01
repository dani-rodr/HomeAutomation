using Microsoft.Extensions.DependencyInjection;

namespace HomeAutomation.apps.Area.Kitchen;

public static class KitchenServiceCollectionExtensions
{
    public static IServiceCollection AddKitchenServices(this IServiceCollection services)
    {
        return services.AddTransient<KitchenEntities>();
    }
}
