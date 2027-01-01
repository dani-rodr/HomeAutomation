using Microsoft.Extensions.DependencyInjection;

namespace HomeAutomation.apps.Area.Bathroom;

public static class BathroomServiceCollectionExtensions
{
    public static IServiceCollection AddBathroomServices(this IServiceCollection services)
    {
        return services.AddTransient<BathroomEntities>();
    }
}
