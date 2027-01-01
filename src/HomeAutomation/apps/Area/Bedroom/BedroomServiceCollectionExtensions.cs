using HomeAutomation.apps.Area.Bedroom.Services.Schedulers;
using Microsoft.Extensions.DependencyInjection;

namespace HomeAutomation.apps.Area.Bedroom;

public static class BedroomServiceCollectionExtensions
{
    public static IServiceCollection AddBedroomServices(this IServiceCollection services)
    {
        return services
            .AddTransient<BedroomEntities>()
            .AddTransient<IAcTemperatureCalculator, AcTemperatureCalculator>()
            .AddTransient<IClimateAutomationScheduler, ClimateAutomationScheduler>();
    }
}
