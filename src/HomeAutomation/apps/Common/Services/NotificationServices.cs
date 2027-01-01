namespace HomeAutomation.apps.Common.Services;

public class NotificationServices(IServices services) : INotificationServices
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
}
