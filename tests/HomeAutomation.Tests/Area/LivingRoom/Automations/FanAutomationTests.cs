using HomeAutomation.apps.Area.LivingRoom;
using HomeAutomation.apps.Area.LivingRoom.Automations;
using HomeAutomation.apps.Area.LivingRoom.Config;

namespace HomeAutomation.Tests.Area.LivingRoom.Automations;

/// <summary>
/// Comprehensive behavioral tests for LivingRoom FanAutomation using clean assertion syntax
/// Tests complex fan coordination logic with multiple fans and cross-area dependencies
/// </summary>
public class FanAutomationTests : AutomationTestBase<FanAutomation>
{
    private MockHaContext _mockHaContext => HaContext;

    private readonly LivingRoomEntities _entities;

    private readonly FanAutomation _automation;

    public FanAutomationTests()
    {
        _entities = _mockHaContext.CreateEntities<LivingRoomEntities>();

        _automation = new FanAutomation(_entities, CreateSettings().Fan, Logger.Object);

        StartAutomation(_automation);

        // Set initial states

        _mockHaContext.SetEntityState(_entities.Fan.MasterSwitch.EntityId, "on");

        _mockHaContext.SetEntityState(_entities.Fan.Presence.EntityId, "off");

        _mockHaContext.SetEntityState(_entities.Fan.Fans[0].EntityId, "off");

        _mockHaContext.SetEntityState(_entities.StandFan.EntityId, "off");

        // Clear any initialization service calls

        _mockHaContext.ClearServiceCalls();
    }

    [Fact]
    public void Construction_Should_InitializeWithShouldActivateFanFalse()
    {
        // Assert - ShouldActivateFan should start as false (verified through behavior)

        _mockHaContext.EmitMotionDetected(_entities.Fan.Presence);

        // Need to wait 3 seconds for motion trigger - simulate time-based trigger

        // Since we can't easily test time delays in unit tests, we'll test the direct method

        // With ShouldActivateFan = false initially, need to check specific behavior

        // The automation only responds to motion after 3 seconds, so direct motion won't trigger immediately

        _mockHaContext.ShouldNeverHaveCalledSwitch(_entities.Fan.Fans[0].EntityId);
    }

    [Fact]
    public void MotionDetectedFor3Seconds_Should_TurnOnCeilingFan()
    {
        // Arrange - Ensure MasterSwitch is on (already set in constructor)

        _mockHaContext.ClearServiceCalls();

        // Act - Simulate motion detection

        _mockHaContext.EmitMotionDetected(_entities.Fan.Presence);

        _mockHaContext.ShouldHaveCalledSwitchExactly(_entities.Fan.Fans[0].EntityId, "turn_on", 0);

        _mockHaContext.AdvanceTimeBySeconds(3);

        // Assert

        _mockHaContext.ShouldHaveCalledSwitchExactly(_entities.Fan.Fans[0].EntityId, "turn_on", 1);
    }

    [Fact]
    public void MotionDetectedFor3Seconds_Should_NotTurnOnStandFan()
    {
        _mockHaContext.EmitMotionDetected(_entities.Fan.Presence);

        _mockHaContext.AdvanceTimeBySeconds(3);

        _mockHaContext.ShouldNeverHaveCalledSwitch(_entities.StandFan.EntityId);
    }

    [Fact]
    public void MotionClearedFor1Minute_Should_TurnOffAllFans()
    {
        // Act - Test motion cleared event processing

        _mockHaContext.SimulateStateChange(_entities.Fan.Presence.EntityId, "on", "off");

        _mockHaContext.ShouldHaveCalledSwitchExactly(_entities.Fan.Fans[0].EntityId, "turn_off", 0);

        _mockHaContext.AdvanceTimeBySeconds(15);

        _mockHaContext.ShouldHaveCalledSwitchExactly(_entities.Fan.Fans[0].EntityId, "turn_off", 0);

        _mockHaContext.AdvanceTimeBySeconds(15);

        _mockHaContext.ShouldHaveCalledSwitchExactly(_entities.Fan.Fans[0].EntityId, "turn_off", 0);

        _mockHaContext.AdvanceTimeBySeconds(15);

        _mockHaContext.ShouldHaveCalledSwitchExactly(_entities.Fan.Fans[0].EntityId, "turn_off", 0);

        _mockHaContext.AdvanceTimeBySeconds(15);

        _mockHaContext.ShouldHaveCalledSwitchExactly(_entities.Fan.Fans[0].EntityId, "turn_off", 1);

        _mockHaContext.ClearServiceCalls();

        _mockHaContext.SimulateStateChange(_entities.Fan.Presence.EntityId, "off", "on");

        _mockHaContext.ShouldHaveCalledSwitchExactly(_entities.Fan.Fans[0].EntityId, "turn_on", 0);

        _mockHaContext.AdvanceTimeBySeconds(3);

        _mockHaContext.ShouldHaveCalledSwitchExactly(_entities.Fan.Fans[0].EntityId, "turn_on", 1);

        _mockHaContext.SimulateStateChange(_entities.Fan.Presence.EntityId, "on", "off");

        _mockHaContext.AdvanceTimeByMinutes(1);

        _mockHaContext.ShouldHaveCalledSwitchExactly(_entities.Fan.Fans[0].EntityId, "turn_off", 1);
    }

    [Fact]
    public void MultipleFansCoordination_Should_HandleCorrectly()
    {
        // Test that the automation handles multiple fans correctly

        // Arrange - Verify all fans exist

        _entities
            .Fan.Fans.Should()
            .HaveCount(2, "LivingRoom should have 2 fans: ceiling and stand");

        var fanIds = _entities.Fan.Fans.Select(f => f.EntityId).ToList();

        fanIds.Should().Contain(_entities.Fan.Fans[0].EntityId);

        fanIds.Should().Contain(_entities.StandFan.EntityId);

        // Act & Assert - Verify fan structure is correct

        _entities.Fan.Fans[0].EntityId.Should().Be("switch.living_room_ceiling_fan");

        _entities.StandFan.EntityId.Should().Be("switch.living_room_stand_fan");
    }

    [Fact]
    public void AutomatedFanOperation_Should_NotThrow()
    {
        // Act - Simulate automated fan operation (automation turning fan on/off)

        var automatedStateChange = StateChangeHelpers.CreateSwitchStateChange(
            _entities.Fan.Fans[0],
            "off",
            "on",
            null // No user ID indicates automation
        );

        // Assert - Should process automated changes without errors

        var act = () => _mockHaContext.EmitStateChange(automatedStateChange);

        act.Should().NotThrow();
    }

    [Fact]
    public void MasterSwitchDisabled_Should_PreventAllFanOperations()
    {
        // Arrange - Disable master switch

        _mockHaContext.SimulateStateChange(_entities.Fan.MasterSwitch.EntityId, "on", "off");

        _mockHaContext.ClearServiceCalls();

        // Act - Try motion detection while automation is disabled

        _mockHaContext.EmitMotionDetected(_entities.Fan.Presence);

        // Assert - No fan operations should occur when master switch is off

        _mockHaContext.ShouldNeverHaveCalledSwitch(_entities.Fan.Fans[0].EntityId);

        _mockHaContext.ShouldNeverHaveCalledSwitch(_entities.StandFan.EntityId);
    }

    [Fact]
    public void Automation_Should_NotThrow_WhenStateChangesOccur()
    {
        // This test ensures automation setup doesn't throw exceptions

        // Act & Assert - Should not throw with various state changes

        var act = () =>
        {
            _mockHaContext.EmitMotionDetected(_entities.Fan.Presence);

            _mockHaContext.EmitMotionCleared(_entities.Fan.Presence);

            _mockHaContext.EmitStateChange(
                StateChangeHelpers.SwitchTurnedOn(_entities.Fan.Fans[0])
            );

            _mockHaContext.EmitStateChange(
                StateChangeHelpers.SwitchTurnedOff(_entities.Fan.Fans[0])
            );
        };

        act.Should().NotThrow();
    }

    [Fact]
    public void FanAutomationBase_Integration_Should_WorkCorrectly()
    {
        // Test integration with FanAutomationBase functionality

        // Verify base class properties are accessible

        _entities.Fan.Fans.Should().NotBeEmpty();

        _entities.Fan.Fans[0].Should().NotBeNull();

        _entities.Fan.Presence.Should().NotBeNull();

        _entities.Fan.MasterSwitch.Should().NotBeNull();

        // Verify the automation can handle base class patterns

        var act = () =>
        {
            // Test typical fan automation patterns

            _mockHaContext.EmitMotionDetected(_entities.Fan.Presence);

            _mockHaContext.EmitMotionCleared(_entities.Fan.Presence);
        };

        act.Should().NotThrow();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _automation.Dispose();
        }

        base.Dispose(disposing);
    }

    private static LivingRoomSettings CreateSettings() =>
        new()
        {
            AirQuality = new LivingRoomAirQualitySettings(),
            Light = TestAreaSettings.LivingRoomLight,
            Fan = TestAreaSettings.LivingRoomFan,
        };
}
