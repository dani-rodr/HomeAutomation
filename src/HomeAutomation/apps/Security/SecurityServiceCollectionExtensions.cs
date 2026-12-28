using Microsoft.Extensions.DependencyInjection;

namespace HomeAutomation.apps.Security;

public static class SecurityServiceCollectionExtensions
{
    public static IServiceCollection AddSecurityServices(this IServiceCollection services)
    {
        return services.AddTransient<SecurityEntities>();
    }
}
