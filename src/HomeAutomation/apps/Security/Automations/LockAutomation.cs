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
    private const int WAIT_FOR_DOOR_IN_SECONDS = 5;

    // An unlock that hasn't been notified yet, because the door may be about to open
    private StateChange? _pendingUnlock;

    protected override IEnumerable<IDisposable> GetPersistentAutomations() => [];

    protected override IEnumerable<IDisposable> GetToggleableAutomations()
    {
        var @lock = entities.Lock;
        var door = entities.FrontDoor;

        yield return @lock.OnLocked().Subscribe(HandleDoorLocked);
        yield return @lock.OnUnlocked().Subscribe(HandleDoorUnlocked);
        yield return @lock
            .OnUnlocked(new(Seconds: WAIT_FOR_DOOR_IN_SECONDS))
            .Subscribe(_ => SendPendingUnlockNotification());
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
        _pendingUnlock = null;
        ClearLockNotification(e);
    }

    private void HandleDoorUnlocked(StateChange e)
    {
        entities.Flytrap.TurnOn();
        _pendingUnlock = e;
    }

    private void ClearLockNotification(StateChange e) =>
        services.NotifyOnePlus13(message: "clear_notification", data: new { tag = LOCK_TAG });

    private void SendPendingUnlockNotification()
    {
        if (TakePendingUnlock() is not { } unlock)
        {
            return;
        }

        services.NotifyOnePlus13(
            message: $"Door was {DescribeUnlock(unlock)}",
            data: GetBaseNotificationData(
                "mdi:lock-open-variant",
                new[] { new { action = LOCK_ACTION, title = "Lock" } }
            ),
            title: "Home Assistant"
        );
    }

    private void SendDoorOpenedNotification(StateChange e) =>
        services.NotifyOnePlus13(
            message: TakePendingUnlock() is { } unlock
                ? $"Door opened, {DescribeUnlock(unlock)}"
                : "Door is opened",
            data: GetBaseNotificationData("mdi:door-open"),
            title: "Home Assistant"
        );

    private StateChange? TakePendingUnlock() => Interlocked.Exchange(ref _pendingUnlock, null);

    private static string DescribeUnlock(StateChange e) =>
        e.IsPhysicallyOperated() ? "physically unlocked" : $"unlocked by {e.Username()}";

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
