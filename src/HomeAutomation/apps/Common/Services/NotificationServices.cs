namespace HomeAutomation.apps.Common.Services;

public class NotificationServices(IServices services, ILogger<NotificationServices> logger)
    : INotificationServices
{
    private readonly NotifyServices _notifyServices = services.Notify;

    public void NotifyOnePlus13(string message, object data, string? title = null)
    {
        _notifyServices.MobileAppOneplus13(
            new()
            {
                Title = title,
                Message = message,
                Data = data,
            }
        );
    }

    public void NotifyMiPad(string message, object data, string? title = null)
    {
        _notifyServices.MobileAppMipad5(
            new()
            {
                Title = title,
                Message = message,
                Data = data,
            }
        );
    }

    public void LaunchAppOnePlus13(string packageName)
    {
        logger.LogDebug(
            "Sending 'command_launch_app' to OnePlus 13 for package: {PackageName}",
            packageName
        );
        NotifyOnePlus13("command_launch_app", new { package_name = packageName });
    }

    public void LaunchAppMiPad(string packageName)
    {
        logger.LogDebug(
            "Sending 'command_launch_app' to MiPad for package: {PackageName}",
            packageName
        );
        NotifyMiPad("command_launch_app", new { package_name = packageName });
    }
}
