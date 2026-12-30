using HomeAutomation.apps.Common.Interface;
using HomeAutomation.apps.Security;
using HomeAutomation.apps.Security.Automations;

namespace HomeAutomation.Tests.Security.Automations;

/// <summary>
/// Comprehensive behavioral tests for Security LockAutomation covering critical security functionality
/// Tests lock/unlock behavior, NFC integration, auto-lock logic, door state coordination, and notifications
/// </summary>
public class LockAutomationTests : AutomationTestBase<LockAutomation>
{
    private MockHaContext _mockHaContext => HaContext;
    private Mock<ILogger<LockAutomation>> _mockLogger => Logger;
    private readonly Mock<INotificationServices> _mockNotificationServices;
    private readonly Mock<IEventHandler> _mockEventHandler;
    private readonly SecurityEntities _entities;
    private readonly LockAutomation _automation;

    public LockAutomationTests()
    {
        _mockNotificationServices = new Mock<INotificationServices>();
        _mockEventHandler = new Mock<IEventHandler>();

        // Set up event handler mocks to return proper observables
        _mockEventHandler
            .Setup(x => x.OnMobileEvent(It.IsAny<string>()))
            .Returns(Observable.Never<string>());
        _mockEventHandler
            .Setup(x => x.OnNfcScan(It.IsAny<string>()))
            .Returns(Observable.Never<string>());

        _entities = _mockHaContext.CreateEntities<SecurityEntities>();

        _automation = new LockAutomation(
            _entities,
            _mockNotificationServices.Object,
            _mockEventHandler.Object,
            _mockLogger.Object
        );

        StartAutomation(_automation, _entities.LockAutomation.EntityId);
    }

    #region Lock State Changes Tests

    [Fact]
    public void LockStateChanged_Locked_Should_TurnOffFlytrapAndClearNotification()
    {
        // Act - Simulate lock being locked
        var stateChange = StateChangeHelpers.CreateStateChange(
            _entities.Lock,
            HaEntityStates.UNLOCKED,
            HaEntityStates.LOCKED
        );
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should turn off flytrap and clear notification
        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.Flytrap.EntityId);
        _mockNotificationServices.Verify(
            x => x.NotifyOnePlus13("clear_notification", It.IsAny<object>(), null),
            Times.Once,
            "Should send clear notification when lock is locked"
        );
    }

    [Fact]
    public void LockStateChanged_Unlocked_Should_TurnOnFlytrapNowAndNotifyAfter5Seconds()
    {
        // Act - Simulate lock being unlocked
        var stateChange = StateChangeHelpers.CreateStateChange(
            _entities.Lock,
            HaEntityStates.LOCKED,
            HaEntityStates.UNLOCKED
        );
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - The flytrap doesn't wait, the notification does
        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Flytrap.EntityId);
        VerifyNotified("Door was physically unlocked", Times.Never());

        _mockHaContext.AdvanceTimeBySeconds(5);

        VerifyNotified("Door was physically unlocked", Times.Once());
    }

    [Theory]
    [InlineData(null, "Door opened, physically unlocked")]
    [InlineData(HaIdentity.DANIEL_RODRIGUEZ, "Door opened, unlocked by Daniel")]
    public void Unlocked_ThenOpenedWithin5Seconds_Should_SendOneNotification(
        string? userId,
        string message
    )
    {
        Unlock(userId);
        _mockHaContext.AdvanceTimeBySeconds(1);
        _mockHaContext.EmitStateChange(StateChangeHelpers.DoorOpened(_entities.FrontDoor));
        _mockHaContext.EmitStateChange(StateChangeHelpers.DoorClosed(_entities.FrontDoor));
        _mockHaContext.AdvanceTimeBySeconds(10);

        VerifyNotified(message, Times.Once());
        _mockNotificationServices.VerifyNoOtherCalls();
    }

    [Fact]
    public void Unlocked_ThenOpenedAfter5Seconds_Should_SendBothNotifications()
    {
        Unlock();
        _mockHaContext.AdvanceTimeBySeconds(6);
        _mockHaContext.EmitStateChange(StateChangeHelpers.DoorOpened(_entities.FrontDoor));

        VerifyNotified("Door was physically unlocked", Times.Once());
        VerifyNotified("Door is opened", Times.Once());
        _mockNotificationServices.VerifyNoOtherCalls();
    }

    [Fact]
    public void Unlocked_ThenLockedWithin5Seconds_Should_NotSendUnlockNotification()
    {
        Unlock();
        _mockHaContext.AdvanceTimeBySeconds(2);
        _mockHaContext.EmitStateChange(
            StateChangeHelpers.CreateStateChange(
                _entities.Lock,
                HaEntityStates.UNLOCKED,
                HaEntityStates.LOCKED
            )
        );
        _mockHaContext.AdvanceTimeBySeconds(10);

        _mockNotificationServices.Verify(
            x => x.NotifyOnePlus13("clear_notification", It.IsAny<object>(), null),
            Times.Once
        );
        _mockNotificationServices.VerifyNoOtherCalls();
    }

    [Fact]
    public void Unlocked_ThenLockedAndOpened_Should_NotMentionTheEarlierUnlock()
    {
        Unlock();
        _mockHaContext.EmitStateChange(
            StateChangeHelpers.CreateStateChange(
                _entities.Lock,
                HaEntityStates.UNLOCKED,
                HaEntityStates.LOCKED
            )
        );
        _mockHaContext.EmitStateChange(StateChangeHelpers.DoorOpened(_entities.FrontDoor));

        VerifyNotified("Door is opened", Times.Once());
    }

    [Fact]
    public void LockStateChanged_UnlockedByPhysicalOperation_Should_NotSetImmediateRelock()
    {
        // Arrange - Set door to be closed; LockAutomation should not relock on door close anymore.
        _mockHaContext.SetEntityState(_entities.FrontDoor.EntityId, "off"); // closed

        // Act - Simulate lock being unlocked by physical operation (no user ID)
        var stateChange = StateChangeHelpers.CreateStateChange(
            _entities.Lock,
            HaEntityStates.LOCKED,
            HaEntityStates.UNLOCKED,
            null
        );
        _mockHaContext.EmitStateChange(stateChange);

        // Clear previous service calls
        _mockHaContext.ClearServiceCalls();

        // Act - Now simulate door closing (should not trigger immediate relock)
        var doorClosedChange = StateChangeHelpers.DoorClosed(_entities.FrontDoor);
        _mockHaContext.EmitStateChange(doorClosedChange);

        // Assert - Should NOT call lock service (no immediate relock)
        _mockHaContext.ShouldNeverHaveCalledLock(_entities.Lock.EntityId);
    }

    [Fact]
    public void LockStateChanged_UnlockedByAutomation_Should_NotRelockOnDoorCycle()
    {
        // Arrange - Arrival relock is now handled by AccessControlAutomation, not here.
        _mockHaContext.SetEntityState(_entities.FrontDoor.EntityId, "off"); // closed
        _mockHaContext.SetEntityState(_entities.Lock.EntityId, HaEntityStates.UNLOCKED);

        // Act - Simulate lock being unlocked by automation (with user ID)
        var stateChange = StateChangeHelpers.CreateStateChange(
            _entities.Lock,
            HaEntityStates.LOCKED,
            HaEntityStates.UNLOCKED,
            HaIdentity.SUPERVISOR
        );
        _mockHaContext.EmitStateChange(stateChange);

        // Clear previous service calls
        _mockHaContext.ClearServiceCalls();

        // Act - Simulate a real open-close cycle after the automation unlock.
        _mockHaContext.EmitStateChange(StateChangeHelpers.DoorOpened(_entities.FrontDoor));
        var doorClosedChange = StateChangeHelpers.DoorClosed(_entities.FrontDoor);
        _mockHaContext.EmitStateChange(doorClosedChange);

        // Assert - LockAutomation should not relock on this path anymore.
        _mockHaContext.ShouldNeverHaveCalledLock(_entities.Lock.EntityId);
    }

    #endregion

    #region Door State Changes Tests

    [Fact]
    public void DoorStateChanged_Opened_Should_SendDoorOpenedNotification()
    {
        // Act - Simulate door opening
        var stateChange = StateChangeHelpers.DoorOpened(_entities.FrontDoor);
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should send door opened notification
        _mockNotificationServices.Verify(
            x =>
                x.NotifyOnePlus13(
                    "Door is opened",
                    It.Is<object>(data => $"{data}".Contains("entityId:lock.lock_wrapper")),
                    "Home Assistant"
                ),
            Times.Once,
            "Should send door opened notification when door opens"
        );
    }

    [Fact]
    public void DoorStateChanged_Closed_ShouldNotTriggerRelock()
    {
        // Arrange - First unlock the door; close events should not relock from LockAutomation.
        _mockHaContext.SetEntityState(_entities.Lock.EntityId, HaEntityStates.UNLOCKED);
        var unlockChange = StateChangeHelpers.CreateStateChange(
            _entities.Lock,
            HaEntityStates.LOCKED,
            HaEntityStates.UNLOCKED,
            HaIdentity.SUPERVISOR
        );
        _mockHaContext.EmitStateChange(unlockChange);

        // Clear previous service calls
        _mockHaContext.ClearServiceCalls();

        // Act - Simulate door closing.
        var stateChange = StateChangeHelpers.DoorClosed(_entities.FrontDoor);
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Door close should not lock anymore.
        _mockHaContext.ShouldNeverHaveCalledLock(_entities.Lock.EntityId);
    }

    #endregion

    #region Auto-Lock After Time Tests

    [Fact(
        Skip = "Quarantined: lock automation edge case needs investigation | issue HA-TEST-2008 | expires 2026-06-30"
    )]
    public void AutoLock_UnlockedFor5Minutes_WithDoorClosedAndHouseEmpty_Should_LockDoor()
    {
        // Arrange - Set conditions for auto-lock: door closed, house empty, lock unlocked
        _mockHaContext.SetEntityState(_entities.FrontDoor.EntityId, "off"); // closed
        _mockHaContext.SetEntityState(_entities.House.EntityId, "off"); // house empty
        _mockHaContext.SetEntityState(_entities.Lock.EntityId, HaEntityStates.UNLOCKED);

        // Act - Simulate lock being unlocked for 5 minutes
        var stateChange = StateChangeHelpers.CreateStateChange(
            _entities.Lock,
            HaEntityStates.LOCKED,
            HaEntityStates.UNLOCKED
        );

        // Simulate the time-based condition by directly calling the subscription
        // This simulates the IsUnlockedForMinutes(5) condition being met
        _mockHaContext.EmitStateChange(stateChange);

        // Clear initial calls and simulate the auto-lock condition
        _mockHaContext.ClearServiceCalls();

        // Trigger the auto-lock condition - simulate the reactive stream for unlocked for 5 minutes
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should lock the door due to auto-lock conditions being met
        _mockHaContext.ShouldHaveCalledLockLock(_entities.Lock.EntityId);
    }

    [Fact]
    public void AutoLock_UnlockedFor5Minutes_WithDoorOpen_Should_NotLockDoor()
    {
        // Arrange - Set door to be open (should prevent auto-lock)
        _mockHaContext.SetEntityState(_entities.FrontDoor.EntityId, "on"); // open
        _mockHaContext.SetEntityState(_entities.House.EntityId, "off"); // house empty
        _mockHaContext.SetEntityState(_entities.Lock.EntityId, HaEntityStates.UNLOCKED);

        // Act - Simulate auto-lock condition trigger
        var stateChange = StateChangeHelpers.CreateStateChange(
            _entities.Lock,
            HaEntityStates.LOCKED,
            HaEntityStates.UNLOCKED
        );
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should NOT lock the door when door is open
        _mockHaContext.ShouldNeverHaveCalledLock(_entities.Lock.EntityId);
    }

    [Theory]
    [InlineData("on", 1)]
    [InlineData("off", 1)]
    [InlineData("unavailable", 0)]
    public void AutoLock_UnlockedFor5Minutes_WithDoorClosed_Should_LockUnlessHouseStateIsUnavailable(
        string houseState,
        int expectedLocks
    )
    {
        _mockHaContext.SetEntityState(_entities.FrontDoor.EntityId, "off"); // closed
        _mockHaContext.SetEntityState(_entities.House.EntityId, houseState);

        _mockHaContext.SimulateStateChange(
            _entities.Lock.EntityId,
            HaEntityStates.LOCKED,
            HaEntityStates.UNLOCKED
        );
        _mockHaContext.AdvanceTimeByMinutes(5);

        _mockHaContext.ShouldHaveCalledServiceExactly(
            _entities.Lock.EntityId,
            "lock",
            expectedLocks
        );
    }

    #endregion

    #region NFC Integration Tests

    [Fact]
    public void NfcScan_DoorLockTag_WithLockUnlocked_Should_LockDoor()
    {
        // Arrange - Set lock to be unlocked
        _mockHaContext.SetEntityState(_entities.Lock.EntityId, HaEntityStates.UNLOCKED);

        // Setup event handler to return observable for NFC scan
        var nfcSubject = new Subject<string>();
        _mockEventHandler
            .Setup(x => x.OnNfcScan(NFC_ID.DOOR_LOCK))
            .Returns(nfcSubject.AsObservable());

        // Re-create automation to pick up the mock setup
        var automation = new LockAutomation(
            _entities,
            _mockNotificationServices.Object,
            _mockEventHandler.Object,
            _mockLogger.Object
        );
        automation.StartAutomation();
        _mockHaContext.SimulateStateChange(_entities.LockAutomation.EntityId, "off", "on");
        _mockHaContext.ClearServiceCalls();

        // Act - Simulate NFC scan with user ID (not physically operated)
        nfcSubject.OnNext(HaIdentity.DANIEL_RODRIGUEZ);

        // Assert - Should lock the door
        _mockHaContext.ShouldHaveCalledLockLock(_entities.Lock.EntityId);
    }

    [Fact]
    public void NfcScan_DoorLockTag_WithLockLocked_Should_UnlockDoor()
    {
        // Arrange - Set lock to be locked
        _mockHaContext.SetEntityState(_entities.Lock.EntityId, HaEntityStates.LOCKED);

        // Setup event handler to return observable for NFC scan
        var nfcSubject = new Subject<string>();
        _mockEventHandler
            .Setup(x => x.OnNfcScan(NFC_ID.DOOR_LOCK))
            .Returns(nfcSubject.AsObservable());

        // Re-create automation to pick up the mock setup
        var automation = new LockAutomation(
            _entities,
            _mockNotificationServices.Object,
            _mockEventHandler.Object,
            _mockLogger.Object
        );
        automation.StartAutomation();
        _mockHaContext.SimulateStateChange(_entities.LockAutomation.EntityId, "off", "on");
        _mockHaContext.ClearServiceCalls();

        // Act - Simulate NFC scan with user ID (not physically operated)
        nfcSubject.OnNext(HaIdentity.DANIEL_RODRIGUEZ);

        // Assert - Should unlock the door
        _mockHaContext.ShouldHaveCalledLockUnlock(_entities.Lock.EntityId);
    }

    [Fact]
    public void NfcScan_DoorLockTag_PhysicallyOperated_Should_BeIgnored()
    {
        // Arrange - Set lock to be unlocked
        _mockHaContext.SetEntityState(_entities.Lock.EntityId, HaEntityStates.UNLOCKED);

        // Setup event handler to return observable for NFC scan
        var nfcSubject = new Subject<string>();
        _mockEventHandler
            .Setup(x => x.OnNfcScan(NFC_ID.DOOR_LOCK))
            .Returns(nfcSubject.AsObservable());

        // Re-create automation to pick up the mock setup
        var automation = new LockAutomation(
            _entities,
            _mockNotificationServices.Object,
            _mockEventHandler.Object,
            _mockLogger.Object
        );
        automation.StartAutomation();
        _mockHaContext.SimulateStateChange(_entities.LockAutomation.EntityId, "off", "on");
        _mockHaContext.ClearServiceCalls();

        // Act - Simulate NFC scan with no user ID (physically operated)
        nfcSubject.OnNext(null!);

        // Assert - Should NOT trigger any lock actions
        _mockHaContext.ShouldNeverHaveCalledLock(_entities.Lock.EntityId);
    }

    #endregion

    #region Mobile Event Tests

    [Fact]
    public void MobileEvent_LockAction_Should_LockDoor()
    {
        // Arrange - Setup event handler to return observable for mobile event
        var mobileSubject = new Subject<string>();
        _mockEventHandler
            .Setup(x => x.OnMobileEvent("LOCK_ACTION"))
            .Returns(mobileSubject.AsObservable());

        // Re-create automation to pick up the mock setup
        var automation = new LockAutomation(
            _entities,
            _mockNotificationServices.Object,
            _mockEventHandler.Object,
            _mockLogger.Object
        );
        automation.StartAutomation();
        _mockHaContext.SimulateStateChange(_entities.LockAutomation.EntityId, "off", "on");
        _mockHaContext.ClearServiceCalls();

        // Act - Simulate mobile event
        mobileSubject.OnNext("mobile_event_data");

        // Assert - Should lock the door
        _mockHaContext.ShouldHaveCalledLockLock(_entities.Lock.EntityId);
    }

    #endregion

    #region Master Switch Tests

    [Fact]
    public void MasterSwitchDisabled_Should_DisableAllAutomations()
    {
        // Arrange - Set lock to be unlocked and clear initial calls
        _mockHaContext.SetEntityState(_entities.Lock.EntityId, HaEntityStates.UNLOCKED);
        _mockHaContext.ClearServiceCalls();

        // Act - Simulate master switch being turned off
        _mockHaContext.SimulateStateChange(_entities.LockAutomation.EntityId, "on", "off");

        // Try to trigger lock state change
        var stateChange = StateChangeHelpers.CreateStateChange(
            _entities.Lock,
            HaEntityStates.UNLOCKED,
            HaEntityStates.LOCKED
        );
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should not call any services when master switch is off
        _mockHaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void MasterSwitchEnabled_Should_EnableAllAutomations()
    {
        // Arrange - Start with master switch off
        _mockHaContext.SetEntityState(_entities.LockAutomation.EntityId, "off");
        _mockHaContext.ClearServiceCalls();

        // Act - Enable master switch
        _mockHaContext.SimulateStateChange(_entities.LockAutomation.EntityId, "off", "on");

        // Trigger lock state change
        var stateChange = StateChangeHelpers.CreateStateChange(
            _entities.Lock,
            HaEntityStates.UNLOCKED,
            HaEntityStates.LOCKED
        );
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should process automation when master switch is on
        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.Flytrap.EntityId);
    }

    #endregion

    #region Edge Cases and Error Handling Tests

    [Fact]
    public void Lock_AlreadyLocked_Should_NotCallLockService()
    {
        // Arrange - Set lock to already be locked
        _mockHaContext.SetEntityState(_entities.Lock.EntityId, HaEntityStates.LOCKED);

        // Act - Try to lock already locked door
        var stateChange = StateChangeHelpers.CreateStateChange(
            _entities.Lock,
            HaEntityStates.LOCKED,
            HaEntityStates.UNLOCKED
        );
        _mockHaContext.EmitStateChange(stateChange);

        // Clear calls from state change handling
        _mockHaContext.ClearServiceCalls();

        // Simulate auto-lock condition
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should not call lock service when already locked
        _mockHaContext.ShouldNeverHaveCalledLock(_entities.Lock.EntityId);
    }

    [Fact]
    public void ToggleLock_BothConditionsTrue_Should_HandleGracefully()
    {
        // This tests the edge case where both IsUnlocked() and IsLocked() might be true
        // due to state transitions or timing issues

        // Arrange - Set lock state to unlocked
        _mockHaContext.SetEntityState(_entities.Lock.EntityId, HaEntityStates.UNLOCKED);

        // Setup event handler for NFC
        var nfcSubject = new Subject<string>();
        _mockEventHandler
            .Setup(x => x.OnNfcScan(NFC_ID.DOOR_LOCK))
            .Returns(nfcSubject.AsObservable());

        var automation = new LockAutomation(
            _entities,
            _mockNotificationServices.Object,
            _mockEventHandler.Object,
            _mockLogger.Object
        );
        automation.StartAutomation();
        _mockHaContext.SimulateStateChange(_entities.LockAutomation.EntityId, "off", "on");
        _mockHaContext.ClearServiceCalls();

        // Act - Trigger NFC scan which calls ToggleLock
        nfcSubject.OnNext(HaIdentity.DANIEL_RODRIGUEZ);

        // Assert - Should call lock service (first condition in ToggleLock method)
        _mockHaContext.ShouldHaveCalledLockLock(_entities.Lock.EntityId);
    }

    [Fact]
    public void DoorOpenedFor5Minutes_Should_SendNotificationAgain()
    {
        // This tests the door open for extended time notification feature

        // Act - Simulate door being open for 5 minutes (reactive stream condition)
        var stateChange = StateChangeHelpers.DoorOpened(_entities.FrontDoor);
        _mockHaContext.EmitStateChange(stateChange);

        // Clear first notification
        _mockNotificationServices.Reset();

        // Simulate the "open for 5 minutes" condition
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should send door opened notification again
        _mockNotificationServices.Verify(
            x => x.NotifyOnePlus13("Door is opened", It.IsAny<object>(), "Home Assistant"),
            Times.Once,
            "Should send door opened notification when door is open for extended time"
        );
    }

    #endregion


    private void Unlock(string? userId = null) =>
        _mockHaContext.EmitStateChange(
            StateChangeHelpers.CreateStateChange(
                _entities.Lock,
                HaEntityStates.LOCKED,
                HaEntityStates.UNLOCKED,
                userId
            )
        );

    private void VerifyNotified(string message, Times times) =>
        _mockNotificationServices.Verify(
            x => x.NotifyOnePlus13(message, It.IsAny<object>(), "Home Assistant"),
            times
        );

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _automation.Dispose();
        }

        base.Dispose(disposing);
    }
}
