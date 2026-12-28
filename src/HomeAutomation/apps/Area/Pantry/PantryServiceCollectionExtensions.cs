using Microsoft.Extensions.DependencyInjection;

namespace HomeAutomation.apps.Area.Pantry;

public static class PantryServiceCollectionExtensions
{
    public static IServiceCollection AddPantryServices(this IServiceCollection services)
    {
        return services.AddTransient<PantryEntities>();
    }
}
