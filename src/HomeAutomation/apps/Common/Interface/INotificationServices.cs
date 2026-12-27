namespace HomeAutomation.apps.Common.Interface;

public interface INotificationServices
{
    public void NotifyOnePlus13(string message, object data, string? title = null);
    public void NotifyMiPad(string message, object data, string? title = null);
    public void LaunchAppOnePlus13(string packageName);
    public void LaunchAppMiPad(string packageName);
}
