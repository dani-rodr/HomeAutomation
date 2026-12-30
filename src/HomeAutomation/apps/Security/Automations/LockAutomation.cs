namespace HomeAutomation.apps.Security.Automations;

public class LockAutomation(
    SecurityEntities entities,
    INotificationServices services,
    IEventHandler eventHandler,
    ILogger<LockAutomation> logger
) : ToggleableAutomation(entities.LockAutomation, logger)
{
    private const string LOCK_TAG = "lock";
    private const string LOCK_ACTION = "LOCK_ACTION";
    private const int AUTO_LOCK_IN_MINUTES = 5;

    protected override IEnumerable<IDisposable> GetPersistentAutomations() => [];

    protected override IEnumerable<IDisposable> GetToggleableAutomations()
    {
        var @lock = entities.Lock;
        var door = entities.FrontDoor;

        yield return @lock.OnLocked().Subscribe(HandleDoorLocked);
        yield return @lock.OnUnlocked().Subscribe(HandleDoorUnlocked);
        yield return @lock
            .OnUnlocked(new(Minutes: AUTO_LOCK_IN_MINUTES))
            .Where(_ => door.IsClosed() && ShouldAutoLockUnlockedDoor)
            .Subscribe(LockIfUnlocked);
        yield return door.OnOpened().Subscribe(SendDoorOpenedNotification);
        yield return door.OnOpened(new(Minutes: AUTO_LOCK_IN_MINUTES))
            .Subscribe(SendDoorOpenedNotification);

        yield return eventHandler.OnMobileEvent(LOCK_ACTION).Subscribe(_ => entities.Lock.Lock());
        yield return eventHandler
            .OnNfcScan(NFC_ID.DOOR_LOCK)
            .Where(e => !HaIdentity.IsPhysicallyOperated(e))
            .Subscribe(ToggleLock);
    }

    private void ToggleLock(string userId)
    {
        if (entities.Lock.IsUnlocked())
        {
            entities.Lock.Lock();
        }
        else if (entities.Lock.IsLocked())
        {
            entities.Lock.Unlock();
        }
    }

    private void LockIfUnlocked(StateChange _)
    {
        if (entities.Lock.IsUnlocked())
        {
            entities.Lock.Lock();
        }
    }

    // Locks whether or not anyone is home, but not while the house state is unavailable
    private bool ShouldAutoLockUnlockedDoor =>
        (entities.House.IsOn() || entities.House.IsOff()) && entities.Lock.IsUnlocked();

    private void HandleDoorLocked(StateChange e)
    {
        entities.Flytrap.TurnOff();
        ClearLockNotification(e);
    }

    private void HandleDoorUnlocked(StateChange e)
    {
        entities.Flytrap.TurnOn();
        SendUnlockedNotification(e);
    }

    private void ClearLockNotification(StateChange e) =>
        services.NotifyOnePlus13(message: "clear_notification", data: new { tag = LOCK_TAG });

    private void SendUnlockedNotification(StateChange e)
    {
        var message = $"Door was unlocked by {e.Username()}";

        if (e.IsPhysicallyOperated())
        {
            message = "Door was physically unlocked";
        }

        services.NotifyOnePlus13(
            message: message,
            data: GetBaseNotificationData(
                "mdi:lock-open-variant",
                new[] { new { action = LOCK_ACTION, title = "Lock" } }
            ),
            title: "Home Assistant"
        );
    }

    private void SendDoorOpenedNotification(StateChange e) =>
        services.NotifyOnePlus13(
            message: "Door is opened",
            data: GetBaseNotificationData("mdi:door-open"),
            title: "Home Assistant"
        );

    private object GetBaseNotificationData(string icon, object? actions = null) =>
        new
        {
            tag = LOCK_TAG,
            clickAction = $"entityId:{entities.Lock.EntityId}",
            visibility = "public",
            notification_icon = icon,
            persistent = true,
            sticky = true,
            actions,
        };
}
