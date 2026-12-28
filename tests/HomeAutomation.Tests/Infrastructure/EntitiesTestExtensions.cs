using HomeAutomation.apps.Common.Services.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace HomeAutomation.Tests.Infrastructure;

public static class EntitiesTestExtensions
{
    /// <summary>
    /// Builds the real entities class of a room, with the same registrations as the app.
    /// </summary>
    public static TEntities CreateEntities<TEntities>(this MockHaContext haContext)
        where TEntities : class
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSingleton<IHaContext>(haContext);
        services.AddSingleton<IScheduler>(haContext.Scheduler);
        services.AddHomeAssistantGenerated();
        services.AddHomeEntitiesAndServices();
        services.AddSingleton(Mock.Of<IAutomationLogPolicy>());

        return services.BuildServiceProvider().GetRequiredService<TEntities>();
    }
}
