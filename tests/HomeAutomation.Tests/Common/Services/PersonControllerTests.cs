using HomeAutomation.apps.Common.Contracts;
using HomeAutomation.apps.Common.Services;

namespace HomeAutomation.Tests.Common.Services;

public class PersonControllerTests : HaContextTestBase
{
    private MockHaContext _mockHaContext => HaContext;
    private readonly TestEntities _entities;
    private readonly Mock<ILogger<PersonController>> _mockLogger;
    private readonly PersonController _controller;
    private readonly List<string> _arrivedHomeEvents = [];
    private readonly List<string> _leftHomeEvents = [];
    private readonly List<string> _directUnlockEvents = [];

    public PersonControllerTests()
    {
        _mockLogger = new Mock<ILogger<PersonController>>();

        _entities = new TestEntities(_mockHaContext);

        _controller = new PersonController(_entities.ToPerson(), _mockLogger.Object);
        _controller.StartAutomation();

        // Subscribe to observables to collect events for testing
        _controller.OnArrived().Subscribe(_arrivedHomeEvents.Add);
        _controller.OnDeparted().Subscribe(_leftHomeEvents.Add);
        _controller.OnUnlocked().Subscribe(_directUnlockEvents.Add);
    }

    private PersonController CreateController(bool unlockOnHomeTrigger) =>
        new(
            _entities.ToPerson() with
            {
                UnlockOnHomeTrigger = unlockOnHomeTrigger,
            },
            _mockLogger.Object
        );

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void ShouldUnlockOnArrival_ForHomeTrigger_Should_FollowSetting(
        bool unlockOnHomeTrigger,
        bool expected
    )
    {
        using var controller = CreateController(unlockOnHomeTrigger);

        controller.ShouldUnlockOnArrival(_entities.HomeTrigger1.EntityId).Should().Be(expected);
    }

    [Fact]
    public void ShouldUnlockOnArrival_ForManualToggle_Should_AlwaysBeTrue()
    {
        using var controller = CreateController(unlockOnHomeTrigger: false);

        controller.ShouldUnlockOnArrival(_entities.Presence.EntityId).Should().BeTrue();
    }

    [Fact]
    public void SetHome_Should_SetLocationToHome_And_IncrementCounter()
    {
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off");

        _controller.SetHome();

        _mockHaContext.ShouldHaveCalledService("input_boolean", "turn_on");
        _mockHaContext.ShouldHaveCalledCounterIncrement(_entities.Counter.EntityId);
    }

    [Fact]
    public void SetAway_Should_SetLocationToAway_And_DecrementCounter()
    {
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on");

        _controller.SetAway();

        _mockHaContext.ShouldHaveCalledService("input_boolean", "turn_off");
        _mockHaContext.ShouldHaveCalledCounterDecrement(_entities.Counter.EntityId);
    }

    [Fact]
    public void ToggleLocation_Should_ChangeWhenPersonIsHome()
    {
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on");

        _mockHaContext.EmitStateChange(
            StateChangeHelpers.CreateButtonPress(_entities.ToggleLocation)
        );
        _mockHaContext.ShouldHaveCalledService("input_boolean", "turn_off");
        _mockHaContext.ShouldHaveCalledCounterDecrement(_entities.Counter.EntityId);
    }

    [Fact]
    public void ToggleLocation_Should_ChangeWhenPersonIsAway()
    {
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off");

        _mockHaContext.EmitStateChange(
            StateChangeHelpers.CreateButtonPress(_entities.ToggleLocation)
        );
        _mockHaContext.ShouldHaveCalledService("input_boolean", "turn_on");
        _mockHaContext.ShouldHaveCalledCounterIncrement(_entities.Counter.EntityId);
    }

    #region Observable Tests

    [Fact]
    public void ArrivedHome_PersonIsAway_SingleTrigger_ShouldEmitEntityId()
    {
        // Arrange - Person is away
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off");

        // Act - Home trigger activates
        var stateChange = StateChangeHelpers.CreateStateChange(_entities.HomeTrigger1, "off", "on");
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should emit the trigger's entity ID
        Assert.Single(_arrivedHomeEvents);
        Assert.Equal(_entities.HomeTrigger1.EntityId, _arrivedHomeEvents[0]);
    }

    [Fact]
    public void ArrivedHome_WhenTriggerIsAlreadyOnBeforeSubscription_ShouldEmitImmediately()
    {
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off");
        _mockHaContext.SetEntityState(_entities.HomeTrigger1.EntityId, "on");

        var events = new List<string>();

        using var subscription = _controller.OnArrived().Subscribe(events.Add);

        events.Should().ContainSingle().Which.Should().Be(_entities.HomeTrigger1.EntityId);
    }

    [Fact]
    public void ArrivedHome_PersonIsHome_ShouldNotEmit()
    {
        // Arrange - Person is already home
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on");

        // Act - Home trigger activates
        var stateChange = StateChangeHelpers.CreateStateChange(_entities.HomeTrigger1, "off", "on");
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should not emit anything
        Assert.Empty(_arrivedHomeEvents);
    }

    [Fact]
    public void ArrivedHome_MultipleTriggers_PersonIsAway_ShouldEmitCorrectEntityIds()
    {
        // Arrange - Person is away
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off");

        // Act - Multiple home triggers activate
        var trigger1Change = StateChangeHelpers.CreateStateChange(
            _entities.HomeTrigger1,
            "off",
            "on"
        );
        var trigger2Change = StateChangeHelpers.CreateStateChange(
            _entities.HomeTrigger2,
            "off",
            "on"
        );
        _mockHaContext.EmitStateChange(trigger1Change);
        _mockHaContext.EmitStateChange(trigger2Change);

        // Assert - Should emit both trigger entity IDs
        Assert.Equal(2, _arrivedHomeEvents.Count);
        Assert.Contains(_entities.HomeTrigger1.EntityId, _arrivedHomeEvents);
        Assert.Contains(_entities.HomeTrigger2.EntityId, _arrivedHomeEvents);
    }

    [Fact]
    public void ArrivedHome_TriggerTurnsOff_ShouldNotEmit()
    {
        // Arrange - Person is away
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off");

        // Act - Home trigger turns off (not on)
        var stateChange = StateChangeHelpers.CreateStateChange(_entities.HomeTrigger1, "on", "off");
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should not emit (only responds to "on" state)
        Assert.Empty(_arrivedHomeEvents);
    }

    [Fact]
    public void LeftHome_PersonIsHome_After60Seconds_ShouldEmitEntityId()
    {
        // Arrange - Person is home
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on");

        // Act - Away trigger turns off
        var stateChange = StateChangeHelpers.CreateStateChange(_entities.AwayTrigger1, "on", "off");
        _mockHaContext.EmitStateChange(stateChange);

        // Advance time by exactly 60 seconds
        _mockHaContext.AdvanceTimeBySeconds(60);

        // Assert - Should emit after delay
        Assert.Single(_leftHomeEvents);
        Assert.Equal(_entities.AwayTrigger1.EntityId, _leftHomeEvents[0]);
    }

    [Fact]
    public void LeftHome_PersonIsAway_ShouldNotEmit()
    {
        // Arrange - Person is already away
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off");

        // Act - Away trigger turns off
        var stateChange = StateChangeHelpers.CreateStateChange(_entities.AwayTrigger1, "on", "off");
        _mockHaContext.EmitStateChange(stateChange);

        // Advance time by 60 seconds
        _mockHaContext.AdvanceTimeBySeconds(60);

        // Assert - Should not emit
        Assert.Empty(_leftHomeEvents);
    }

    [Fact]
    public void Departed_Immediate_ShouldEmit()
    {
        // Arrange - Person is home
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on");

        // Act - Away trigger turns off
        var stateChange = StateChangeHelpers.CreateStateChange(_entities.AwayTrigger1, "on", "off");
        _mockHaContext.EmitStateChange(stateChange);

        // Advance time by only 59 seconds (before delay)
        _mockHaContext.AdvanceTimeBySeconds(59);

        // Assert - Should not emit before delay completes
        Assert.NotEmpty(_leftHomeEvents);
    }

    [Fact]
    public void Departed_WhenTriggerIsAlreadyOffBeforeSubscription_ShouldEmitImmediately()
    {
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on");
        _mockHaContext.SetEntityState(_entities.AwayTrigger1.EntityId, "off");

        var events = new List<string>();

        using var subscription = _controller.OnDeparted().Subscribe(events.Add);

        events.Should().ContainSingle().Which.Should().Be(_entities.AwayTrigger1.EntityId);
    }

    [Fact]
    public void LeftHome_MultipleAwayTriggers_PersonIsHome_ShouldEmitForValidTriggers()
    {
        // Arrange - Person is home
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on");

        // Act - Multiple away triggers turn off at slightly different times
        var trigger1Change = StateChangeHelpers.CreateStateChange(
            _entities.AwayTrigger1,
            "on",
            "off"
        );
        var trigger2Change = StateChangeHelpers.CreateStateChange(
            _entities.AwayTrigger2,
            "on",
            "off"
        );

        _mockHaContext.EmitStateChange(trigger1Change);
        _mockHaContext.EmitStateChange(trigger2Change);

        // Advance time by 60 seconds from the second trigger
        _mockHaContext.AdvanceTimeBySeconds(60);

        // Assert - Each trigger should emit 2 events
        Assert.True(
            _leftHomeEvents.Count == 2,
            $"Expected at least 2 event, got {_leftHomeEvents.Count}"
        );
        Assert.True(
            _leftHomeEvents.All(id =>
                id == _entities.AwayTrigger1.EntityId || id == _entities.AwayTrigger2.EntityId
            ),
            "All emitted events should be from valid away triggers"
        );
    }

    [Fact]
    public void LeftHome_MultipleTriggersSequential_PersonIsHome_ShouldEmitBoth()
    {
        // Arrange - Person is home
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on");

        // Act - First trigger turns off, wait for it to complete, then second trigger
        var trigger1Change = StateChangeHelpers.CreateStateChange(
            _entities.AwayTrigger1,
            "on",
            "off"
        );
        _mockHaContext.EmitStateChange(trigger1Change);

        // Advance time by 60 seconds for first trigger
        _mockHaContext.AdvanceTimeBySeconds(60);

        // Verify first trigger emitted
        Assert.Single(_leftHomeEvents);
        Assert.Equal(_entities.AwayTrigger1.EntityId, _leftHomeEvents[0]);

        // Second trigger turns off
        var trigger2Change = StateChangeHelpers.CreateStateChange(
            _entities.AwayTrigger2,
            "on",
            "off"
        );
        _mockHaContext.EmitStateChange(trigger2Change);

        // Advance time by 60 seconds for second trigger
        _mockHaContext.AdvanceTimeBySeconds(60);

        // Assert - Should have both trigger entity IDs
        Assert.Equal(2, _leftHomeEvents.Count);
        Assert.Contains(_entities.AwayTrigger1.EntityId, _leftHomeEvents);
        Assert.Contains(_entities.AwayTrigger2.EntityId, _leftHomeEvents);
    }

    [Fact]
    public void LeftHome_TriggerTurnsOn_ShouldNotEmit()
    {
        // Arrange - Person is home
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on");

        // Act - Away trigger turns on (not off)
        var stateChange = StateChangeHelpers.CreateStateChange(_entities.AwayTrigger1, "off", "on");
        _mockHaContext.EmitStateChange(stateChange);

        // Advance time by 60 seconds
        _mockHaContext.AdvanceTimeBySeconds(60);

        // Assert - Should not emit (only responds to "off" state)
        Assert.Empty(_leftHomeEvents);
    }

    [Fact]
    public void DirectUnlock_SingleTrigger_ShouldEmitEntityIdImmediately()
    {
        // Act - Direct unlock trigger activates
        var stateChange = StateChangeHelpers.CreateStateChange(
            _entities.DirectUnlockTrigger1,
            "off",
            "on"
        );
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should emit immediately (no delay)
        Assert.Single(_directUnlockEvents);
        Assert.Equal(_entities.DirectUnlockTrigger1.EntityId, _directUnlockEvents[0]);
    }

    [Fact]
    public void DirectUnlock_WhenTriggerIsAlreadyOnBeforeSubscription_ShouldEmitImmediately()
    {
        _mockHaContext.SetEntityState(_entities.DirectUnlockTrigger1.EntityId, "on");

        var events = new List<string>();

        using var subscription = _controller.OnUnlocked().Subscribe(events.Add);

        events.Should().ContainSingle().Which.Should().Be(_entities.DirectUnlockTrigger1.EntityId);
    }

    [Fact]
    public void DirectUnlock_MultipleTriggers_ShouldEmitAllEntityIds()
    {
        // Act - Multiple direct unlock triggers activate
        var trigger1Change = StateChangeHelpers.CreateStateChange(
            _entities.DirectUnlockTrigger1,
            "off",
            "on"
        );
        var trigger2Change = StateChangeHelpers.CreateStateChange(
            _entities.DirectUnlockTrigger2,
            "off",
            "on"
        );
        _mockHaContext.EmitStateChange(trigger1Change);
        _mockHaContext.EmitStateChange(trigger2Change);

        // Assert - Should emit both trigger entity IDs
        Assert.Equal(2, _directUnlockEvents.Count);
        Assert.Contains(_entities.DirectUnlockTrigger1.EntityId, _directUnlockEvents);
        Assert.Contains(_entities.DirectUnlockTrigger2.EntityId, _directUnlockEvents);
    }

    [Fact]
    public void DirectUnlock_TriggerTurnsOff_ShouldNotEmit()
    {
        // Act - Direct unlock trigger turns off (not on)
        var stateChange = StateChangeHelpers.CreateStateChange(
            _entities.DirectUnlockTrigger1,
            "on",
            "off"
        );
        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should not emit (only responds to "on" state)
        Assert.Empty(_directUnlockEvents);
    }

    [Fact]
    public void Name_ShouldReturnConfiguredName()
    {
        // Act & Assert
        Assert.Equal("Test Person", _controller.Name);
    }

    [Fact]
    public void Dispose_ShouldNotThrowException()
    {
        // Act - Dispose should not throw
        var exception = Record.Exception(() => _controller.Dispose());

        // Assert - No exception should be thrown
        Assert.Null(exception);
    }

    #endregion

    #region Subject and Toggle Tests

    [Fact]
    public void ToggleLocation_PersonIsHome_ShouldTriggerLeftHomeSubjectAndSetAway()
    {
        // Arrange - Person is home
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on");

        // Act - Press toggle button
        var buttonPress = StateChangeHelpers.CreateButtonPress(_entities.ToggleLocation);
        _mockHaContext.EmitStateChange(buttonPress);

        // Assert - Should emit person entity ID via subject and call SetAway
        Assert.Single(_leftHomeEvents);
        Assert.Equal(_entities.Presence.EntityId, _leftHomeEvents[0]);
        _mockHaContext.ShouldHaveCalledService("input_boolean", "turn_off");
        _mockHaContext.ShouldHaveCalledCounterDecrement(_entities.Counter.EntityId);
    }

    [Fact]
    public void ToggleLocation_PersonIsAway_ShouldTriggerArrivedHomeSubjectAndSetHome()
    {
        // Arrange - Person is away
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off");

        // Act - Press toggle button
        var buttonPress = StateChangeHelpers.CreateButtonPress(_entities.ToggleLocation);
        _mockHaContext.EmitStateChange(buttonPress);

        // Assert - Should emit person entity ID via subject and call SetHome
        Assert.Single(_arrivedHomeEvents);
        Assert.Equal(_entities.Presence.EntityId, _arrivedHomeEvents[0]);
        _mockHaContext.ShouldHaveCalledService("input_boolean", "turn_on");
        _mockHaContext.ShouldHaveCalledCounterIncrement(_entities.Counter.EntityId);
    }

    [Fact]
    public void ArrivedHome_MergesPhysicalTriggersAndSubjectEvents()
    {
        // Arrange - Person is away
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off");

        // Act - Trigger both physical sensor and toggle button
        var sensorTrigger = StateChangeHelpers.CreateStateChange(
            _entities.HomeTrigger1,
            "off",
            "on"
        );
        _mockHaContext.EmitStateChange(sensorTrigger);

        var buttonPress = StateChangeHelpers.CreateButtonPress(_entities.ToggleLocation);
        _mockHaContext.EmitStateChange(buttonPress);

        // Assert - Should have both events: sensor entity ID and person entity ID
        Assert.Equal(2, _arrivedHomeEvents.Count);
        Assert.Contains(_entities.HomeTrigger1.EntityId, _arrivedHomeEvents);
        Assert.Contains(_entities.Presence.EntityId, _arrivedHomeEvents);
    }

    [Fact]
    public void LeftHome_MergesPhysicalTriggersAndSubjectEvents()
    {
        // Arrange - Person is home
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on");

        // Act - First trigger physical sensor
        var sensorTrigger = StateChangeHelpers.CreateStateChange(
            _entities.AwayTrigger1,
            "on",
            "off"
        );
        _mockHaContext.EmitStateChange(sensorTrigger);

        // Advance time by 60 seconds for sensor delay
        _mockHaContext.AdvanceTimeBySeconds(60);

        // Verify sensor event emitted
        Assert.Single(_leftHomeEvents);
        Assert.Equal(_entities.AwayTrigger1.EntityId, _leftHomeEvents[0]);

        // Then trigger toggle button (should emit immediately via subject)
        var buttonPress = StateChangeHelpers.CreateButtonPress(_entities.ToggleLocation);
        _mockHaContext.EmitStateChange(buttonPress);

        // Assert - Should have both events: sensor entity ID and person entity ID
        Assert.Equal(2, _leftHomeEvents.Count);
        Assert.Contains(_entities.AwayTrigger1.EntityId, _leftHomeEvents);
        Assert.Contains(_entities.Presence.EntityId, _leftHomeEvents);
    }

    [Fact]
    public void ToggleLocation_MultipleTogglesPresses_ShouldEmitMultipleEvents()
    {
        // Arrange - Person starts away
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off");

        // Act - Toggle multiple times (away -> home -> away -> home)
        var buttonPress1 = StateChangeHelpers.CreateButtonPress(_entities.ToggleLocation);
        _mockHaContext.EmitStateChange(buttonPress1); // Should go home

        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on"); // Update state after SetHome

        var buttonPress2 = StateChangeHelpers.CreateButtonPress(_entities.ToggleLocation);
        _mockHaContext.EmitStateChange(buttonPress2); // Should go away

        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off"); // Update state after SetAway

        var buttonPress3 = StateChangeHelpers.CreateButtonPress(_entities.ToggleLocation);
        _mockHaContext.EmitStateChange(buttonPress3); // Should go home again

        // Assert - Should have alternating events
        Assert.Equal(2, _arrivedHomeEvents.Count); // Two arrivals (button 1 and 3)
        Assert.Single(_leftHomeEvents); // One departure (button 2)
        Assert.All(
            _arrivedHomeEvents,
            eventId => Assert.Equal(_entities.Presence.EntityId, eventId)
        );
        Assert.All(_leftHomeEvents, eventId => Assert.Equal(_entities.Presence.EntityId, eventId));
    }

    [Fact]
    public void SubjectEventsEmitPersonEntityId_PhysicalTriggersEmitSensorEntityId()
    {
        // Arrange - Person is away for arrived test, home for left test
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off");

        // Act & Assert - ArrivedHome: Physical trigger emits sensor ID
        var homeSensorTrigger = StateChangeHelpers.CreateStateChange(
            _entities.HomeTrigger1,
            "off",
            "on"
        );
        _mockHaContext.EmitStateChange(homeSensorTrigger);

        Assert.Single(_arrivedHomeEvents);
        Assert.Equal(_entities.HomeTrigger1.EntityId, _arrivedHomeEvents[0]);

        // Change person to home for left test
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "on");

        // Act & Assert - LeftHome: Physical trigger emits sensor ID after delay
        var awaySensorTrigger = StateChangeHelpers.CreateStateChange(
            _entities.AwayTrigger1,
            "on",
            "off"
        );
        _mockHaContext.EmitStateChange(awaySensorTrigger);
        _mockHaContext.AdvanceTimeBySeconds(60);

        Assert.Single(_leftHomeEvents);
        Assert.Equal(_entities.AwayTrigger1.EntityId, _leftHomeEvents[0]);

        // Act & Assert - Toggle emits person entity ID
        var buttonPress = StateChangeHelpers.CreateButtonPress(_entities.ToggleLocation);
        _mockHaContext.EmitStateChange(buttonPress);

        Assert.Equal(2, _leftHomeEvents.Count);
        Assert.Equal(_entities.Presence.EntityId, _leftHomeEvents[1]); // Second event should be presence ID
    }

    [Fact]
    public void SubjectsAfterDisposal_ShouldNotEmitEvents()
    {
        // Arrange - Person is away, set up initial state
        _mockHaContext.SetEntityState(_entities.Presence.EntityId, "off");

        // Act - Dispose the controller
        _controller.Dispose();

        // Clear any existing events
        _arrivedHomeEvents.Clear();
        _leftHomeEvents.Clear();

        // Try to trigger toggle button after disposal
        var buttonPress = StateChangeHelpers.CreateButtonPress(_entities.ToggleLocation);
        _mockHaContext.EmitStateChange(buttonPress);

        // Assert - Should not emit any events after disposal
        Assert.Empty(_arrivedHomeEvents);
        Assert.Empty(_leftHomeEvents);
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _controller.Dispose();
        }

        base.Dispose(disposing);
    }

    private class TestEntities(IHaContext context)
    {
        public InputBooleanEntity Presence => new(context, "input_boolean.test_presence");
        public CounterEntity Counter => new(context, "counter.test_home_counter");
        public ButtonEntity ToggleLocation => new(context, "button.test_toggle");

        // Multiple triggers for comprehensive testing
        public BinarySensorEntity HomeTrigger1 => new(context, "binary_sensor.home_trigger_1");
        public BinarySensorEntity HomeTrigger2 => new(context, "binary_sensor.home_trigger_2");
        public BinarySensorEntity AwayTrigger1 => new(context, "binary_sensor.away_trigger_1");
        public BinarySensorEntity AwayTrigger2 => new(context, "binary_sensor.away_trigger_2");
        public BinarySensorEntity DirectUnlockTrigger1 =>
            new(context, "binary_sensor.direct_unlock_1");
        public BinarySensorEntity DirectUnlockTrigger2 =>
            new(context, "binary_sensor.direct_unlock_2");

        public TrackedPerson ToPerson() =>
            new()
            {
                Name = "Test Person",
                Presence = Presence,
                Counter = Counter,
                ToggleLocation = ToggleLocation,
                HomeTriggers = [HomeTrigger1, HomeTrigger2],
                AwayTriggers = [AwayTrigger1, AwayTrigger2],
                DirectUnlockTriggers = [DirectUnlockTrigger1, DirectUnlockTrigger2],
                UnlockOnHomeTrigger = true,
            };
    }
}
