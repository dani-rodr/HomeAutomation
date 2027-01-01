using Microsoft.Extensions.DependencyInjection;

namespace HomeAutomation.apps.Area.Bedroom;

public static class BedroomServiceCollectionExtensions
{
    public static IServiceCollection AddBedroomServices(this IServiceCollection services)
    {
        return services.AddTransient<BedroomEntities>();
    }
}
