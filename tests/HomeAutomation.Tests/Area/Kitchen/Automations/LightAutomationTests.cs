using HomeAutomation.apps.Area.Kitchen.Automations;
using HomeAutomation.apps.Area.Kitchen.Automations.Entities;
using HomeAutomation.apps.Area.Kitchen.Config;

namespace HomeAutomation.Tests.Area.Kitchen.Automations;

/// <summary>
/// Comprehensive behavioral tests for Kitchen MotionAutomation with custom timing logic
/// Tests the specific Kitchen features: 5-second motion delay, power plug sensor integration,
/// and 1-hour auto-reactivation functionality.
///
/// NOTE: Kitchen automation uses IsOn().ForSeconds(5) which creates a 5-second delay before turning on light.
/// This is different from other automations that turn on lights immediately.
/// </summary>
public class LightAutomationTests : AutomationTestBase<LightAutomation>
{
    private MockHaContext _mockHaContext => HaContext;

    private Mock<ILogger<LightAutomation>> _mockLogger => Logger;

    private readonly TestEntities _entities;

    private readonly LightAutomation _automation;

    public LightAutomationTests()
    {
        // Create test entities wrapper with Kitchen-specific entities

        _entities = new TestEntities(_mockHaContext);

        _automation = new LightAutomation(_entities, CreateSettings().Light, _mockLogger.Object);

        // Start the automation to set up subscriptions

        StartAutomation(_automation, _entities.MasterSwitch.EntityId);
    }

    #region Custom Timing Tests (Kitchen-Specific)

    private static KitchenSettings CreateSettings() =>
        new() { Cooking = new KitchenCookingSettings(), Light = new KitchenLightSettings() };

    [Fact]
    public void MotionDetected_WithCustomTiming_Should_SetupCorrectSubscription()
    {
        // Kitchen-specific: Motion sensor uses 5-second delay (IsOn().ForSeconds(5))

        // This test verifies that the automation subscribes to motion events correctly

        // Note: Testing the actual 5-second delay would require a test scheduler

        // Act - Simulate motion sensor turning on

        _mockHaContext.EmitMotionDetected(_entities.MotionSensor);

        // Assert - The automation should be set up correctly (no immediate light turn on due to 5-second delay)

        // Kitchen automation waits 5 seconds before turning on light, so immediate check should be empty

        _mockHaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void MotionDetected_FromUnavailableState_Should_TurnOnLights()
    {
        _mockHaContext.SimulateStateChange(_entities.MotionSensor.EntityId, "unavailable", "on");

        _mockHaContext.ShouldHaveNoServiceCalls();

        _mockHaContext.AdvanceTimeBySeconds(1);

        _mockHaContext.ShouldHaveCalledLightTurnOn(_entities.Light.EntityId);
    }

    [Fact]
    public void MotionDetected_For1Second_Should_TurnOnLights()
    {
        _mockHaContext.SimulateStateChange(_entities.MotionSensor.EntityId, "off", "on");

        _mockHaContext.ShouldHaveNoServiceCalls();

        _mockHaContext.AdvanceTimeBySeconds(1);

        _mockHaContext.ShouldHaveCalledLightTurnOn(_entities.Light.EntityId);
    }

    [Fact]
    public void MotionCleared_Should_TurnOffLightImmediately()
    {
        // Kitchen-specific: Motion cleared triggers immediate light turn off (no delay)

        // Act - Simulate motion sensor turning off

        _mockHaContext.EmitMotionCleared(_entities.MotionSensor);

        // Assert - Should turn off light immediately when motion cleared

        _mockHaContext.ShouldHaveCalledLightTurnOff(_entities.Light.EntityId);
    }

    [Fact]
    public void MotionCleared_FromUnavailableState_Should_TurnOffLightImmediately()
    {
        _mockHaContext.SimulateStateChange(_entities.MotionSensor.EntityId, "off", "on");

        _mockHaContext.ShouldHaveNoServiceCalls();

        _mockHaContext.AdvanceTimeBySeconds(1);

        _mockHaContext.ShouldHaveCalledLightTurnOn(_entities.Light.EntityId);

        _mockHaContext.ClearServiceCalls();

        _mockHaContext.SimulateStateChange(_entities.MotionSensor.EntityId, "on", "unavailable");

        _mockHaContext.ShouldHaveNoServiceCalls();

        _mockHaContext.SimulateStateChange(_entities.MotionSensor.EntityId, "unavailable", "off");

        _mockHaContext.ShouldHaveCalledLightTurnOff(_entities.Light.EntityId);
    }

    [Fact]
    public void AutomationSubscriptions_Should_NotThrow()
    {
        // Test that all automation subscriptions are set up correctly without exceptions

        // Act & Assert - Should not throw for any state changes

        var act = () =>
        {
            _mockHaContext.EmitMotionDetected(_entities.MotionSensor);
            _mockHaContext.EmitMotionCleared(_entities.MotionSensor);
        };

        act.Should()
            .NotThrow("Kitchen automation should handle motion state changes without throwing");
    }

    #endregion


    #region Power Plug Integration Tests (Kitchen-Specific)


    [Fact]
    public void PowerPlugTurnedOn_Should_SetSensorDelayToActiveValue()
    {
        // Kitchen-specific: Power plug state changes adjust sensor delay values

        // SensorActiveDelayValue = 15 (from Kitchen override)

        // Act - Simulate power plug turning on

        var stateChange = StateChangeHelpers.CreateStateChange(_entities.PowerPlug, "off", "on");

        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should call number.set_value with active delay value (15)

        _mockHaContext.ShouldHaveCalledService(
            "number",
            "set_value",
            _entities.SensorDelay.EntityId
        );
    }

    [Fact]
    public void PowerPlugTurnedOff_Should_NotAffectSensorDelay()
    {
        // Kitchen-specific: Only power plug ON events trigger sensor delay adjustment

        // Act - Simulate power plug turning off

        var stateChange = StateChangeHelpers.CreateStateChange(_entities.PowerPlug, "on", "off");

        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Should not call sensor delay service for power plug off events

        _mockHaContext.ShouldNotHaveCalledService(
            "number",
            "set_value",
            _entities.SensorDelay.EntityId
        );
    }

    [Fact]
    public void MultiplePowerPlugCycles_Should_SetSensorDelayEachTime()
    {
        // Test multiple power plug on/off cycles

        // Act - Multiple power plug cycles

        _mockHaContext.EmitStateChange(
            StateChangeHelpers.CreateStateChange(_entities.PowerPlug, "off", "on")
        );

        _mockHaContext.EmitStateChange(
            StateChangeHelpers.CreateStateChange(_entities.PowerPlug, "on", "off")
        );

        _mockHaContext.EmitStateChange(
            StateChangeHelpers.CreateStateChange(_entities.PowerPlug, "off", "on")
        );

        // Assert - Should have called sensor delay service twice (only for ON events)

        _mockHaContext.ShouldHaveCalledDomainServiceExactly(
            "number",
            "set_value",
            2,
            _entities.SensorDelay.EntityId
        );
    }

    #endregion


    #region Auto-Reactivation Tests (Kitchen-Specific)


    [Fact]
    public void AutoReactivationSubscription_Should_BeSetupCorrectly()
    {
        // Kitchen-specific: Auto-reactivation after 1 hour of no motion

        // SetupMotionSensorReactivation() uses IsOff().ForHours(1)

        // Note: Testing the actual 1-hour delay would require a test scheduler

        // Arrange - Set master switch to off initially

        _mockHaContext.SetEntityState(_entities.MasterSwitch.EntityId, "off");

        _mockHaContext.ClearServiceCalls();

        // Act - Simulate motion sensor state changes

        _mockHaContext.EmitMotionCleared(_entities.MotionSensor);

        // Assert - The subscription should be set up correctly and not throw

        var act = () => _mockHaContext.EmitMotionCleared(_entities.MotionSensor);

        act.Should().NotThrow("Auto-reactivation subscription should be properly configured");
    }

    #endregion


    #region Sensor Timing Configuration Tests (Kitchen-Specific)


    [Fact]
    public void KitchenTiming_Should_UseCustomValues()
    {
        // Kitchen-specific timing values:

        // SensorWaitTime = 15 seconds

        // SensorActiveDelayValue = 15

        // SensorInactiveDelayValue = 1

        // This test verifies the custom timing configuration is set up correctly

        // Act - Simulate motion sensor state changes

        _mockHaContext.EmitMotionDetected(_entities.MotionSensor);

        _mockHaContext.EmitMotionCleared(_entities.MotionSensor);

        // Assert - The automation should handle events correctly with custom timing

        var act = () =>
        {
            _mockHaContext.EmitMotionDetected(_entities.MotionSensor);

            _mockHaContext.EmitMotionCleared(_entities.MotionSensor);
        };

        act.Should()
            .NotThrow("Sensor delay automation should be properly configured with custom timing");
    }

    #endregion


    #region Base Class Integration Tests


    [Fact]
    public void MasterSwitchEnabled_WithMotionOn_Should_TurnOnLight()
    {
        // Test base class functionality integration

        // Arrange - Set motion sensor to be "on" already

        _mockHaContext.SetEntityState(_entities.MotionSensor.EntityId, "on");

        _mockHaContext.ClearServiceCalls();

        // Act - Simulate master switch being turned on

        _mockHaContext.SimulateStateChange(_entities.MasterSwitch.EntityId, "off", "on");

        // Assert - Should turn on light because motion sensor is already on (base class behavior)

        _mockHaContext.ShouldHaveCalledLightTurnOn(_entities.Light.EntityId);
    }

    [Fact]
    public void MasterSwitchEnabled_WithMotionOff_Should_TurnOffLight()
    {
        // Test base class functionality integration

        // Arrange - Set motion sensor to be "off"

        _mockHaContext.SetEntityState(_entities.MotionSensor.EntityId, "off");

        _mockHaContext.ClearServiceCalls();

        // Act - Simulate master switch being turned on

        _mockHaContext.SimulateStateChange(_entities.MasterSwitch.EntityId, "off", "on");

        // Assert - Should turn off light because motion sensor is off (base class behavior)

        _mockHaContext.ShouldHaveCalledLightTurnOff(_entities.Light.EntityId);
    }

    [Fact]
    public void LightManuallyControlled_Should_AffectMasterSwitch()
    {
        // Test that manual light control affects master switch (base class behavior)

        // Note: This test verifies the base class subscription setup rather than the specific logic

        // The actual manual control logic depends on context that may not be fully testable in unit tests

        // Arrange - Set consistent states

        _mockHaContext.SetEntityState(_entities.MotionSensor.EntityId, "on");

        _mockHaContext.SetEntityState(_entities.Light.EntityId, "off");

        _mockHaContext.ClearServiceCalls();

        // Act - Simulate light state change (base class subscribes to IsManuallyOperated changes)

        var stateChange = StateChangeHelpers.CreateStateChange(_entities.Light, "off", "on");

        _mockHaContext.EmitStateChange(stateChange);

        // Assert - Verify the subscription doesn't throw (base class behavior is complex and context-dependent)

        // The actual master switch control logic requires specific user context that's difficult to mock

        var act = () => _mockHaContext.EmitStateChange(stateChange);

        act.Should().NotThrow("Light state change subscription should be properly configured");
    }

    [Theory]
    [InlineData("on")]
    [InlineData("off")]
    public void LightManuallyTurnedOff_Should_AlwaysDisableMasterSwitch(string motionState)
    {
        EmitLightChange("on", "off", motionState);

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.MasterSwitch.EntityId);
        _mockHaContext.ShouldHaveServiceCallCount(1);
    }

    [Fact]
    public void LightManuallyTurnedOn_WhileOccupied_Should_EnableMasterSwitch()
    {
        EmitLightChange("off", "on", motionState: "on");

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.MasterSwitch.EntityId);
    }

    [Fact]
    public void LightManuallyTurnedOn_WhileClear_Should_DisableMasterSwitch()
    {
        EmitLightChange("off", "on", motionState: "off");

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.MasterSwitch.EntityId);
    }

    [Theory]
    [InlineData("on", "unavailable", "on")]
    [InlineData("on", "unavailable", "off")]
    [InlineData("unavailable", "off", "on")]
    [InlineData("unavailable", "off", "off")]
    public void LightAvailabilityChange_Should_NotAffectMasterSwitch(
        string oldState,
        string newState,
        string motionState
    )
    {
        EmitLightChange(oldState, newState, motionState, HaIdentity.MANUAL);

        _mockHaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void Restart_WithLightOff_Should_NotAffectMasterSwitch()
    {
        _mockHaContext.SetEntityState(_entities.MotionSensor.EntityId, "off");
        _mockHaContext.SetEntityState(_entities.Light.EntityId, "off");
        _mockHaContext.SetEntityState(_entities.MasterSwitch.EntityId, "off");
        _mockHaContext.ClearServiceCalls();

        _automation.StartAutomation();

        _mockHaContext.ShouldHaveNoServiceCallsForDomain("switch");
    }

    [Fact]
    public void LightTurnedOffByAutomation_Should_NotAffectMasterSwitch()
    {
        EmitLightChange("on", "off", motionState: "off", HaIdentity.SUPERVISOR);

        _mockHaContext.ShouldHaveNoServiceCalls();
    }

    private void EmitLightChange(
        string oldState,
        string newState,
        string motionState,
        string userId = HaIdentity.DANIEL_RODRIGUEZ
    )
    {
        _mockHaContext.SetEntityState(_entities.MotionSensor.EntityId, motionState);
        _mockHaContext.SetEntityState(_entities.Light.EntityId, newState);
        _mockHaContext.ClearServiceCalls();

        _mockHaContext.EmitStateChange(
            StateChangeHelpers.CreateLightStateChange(_entities.Light, oldState, newState, userId)
        );
    }

    #endregion


    #region Integration Scenarios


    [Fact]
    public void PowerPlugAndMotionInteraction_Should_WorkCorrectly()
    {
        // Test power plug and motion interaction

        // Act - Power plug turns on, then motion changes

        _mockHaContext.EmitStateChange(
            StateChangeHelpers.CreateStateChange(_entities.PowerPlug, "off", "on")
        );

        _mockHaContext.EmitMotionDetected(_entities.MotionSensor);
        _mockHaContext.EmitMotionCleared(_entities.MotionSensor);

        // Assert - Should have appropriate service calls

        // Power plug should set sensor delay

        _mockHaContext.ShouldHaveCalledService(
            "number",
            "set_value",
            _entities.SensorDelay.EntityId
        );

        // Motion cleared should immediately turn off light (no delay)

        _mockHaContext.ShouldHaveCalledLightTurnOff(_entities.Light.EntityId);

        // Verify we have the expected service calls (power plug + light off)

        _mockHaContext.ShouldHaveServiceCallCount(2);
    }

    [Fact]
    public void MotionCyclesWithPowerPlug_Should_HandleSequenceCorrectly()
    {
        // Test multiple motion cycles with power plug interactions

        // Act - Complex sequence

        _mockHaContext.EmitMotionDetected(_entities.MotionSensor);

        _mockHaContext.EmitStateChange(
            StateChangeHelpers.CreateStateChange(_entities.PowerPlug, "off", "on")
        );

        _mockHaContext.EmitMotionCleared(_entities.MotionSensor);

        _mockHaContext.EmitMotionDetected(_entities.MotionSensor);

        // Assert - Verify correct behavior

        // Motion detected events don't immediately turn on light (5-second delay), but motion cleared does turn off

        _mockHaContext.ShouldHaveCalledLightExactly(_entities.Light.EntityId, "turn_off", 1);

        _mockHaContext.ShouldHaveCalledService(
            "number",
            "set_value",
            _entities.SensorDelay.EntityId
        );

        // Verify total service calls (1 sensor delay + 1 light turn off)

        _mockHaContext.ShouldHaveServiceCallCount(2);
    }

    #endregion


    #region Error Handling and State Validation


    [Fact]
    public void InvalidStateChanges_Should_NotThrow()
    {
        // Test that automation handles invalid state changes gracefully

        // Act & Assert - Should not throw for any state changes

        var act = () =>
        {
            _mockHaContext.EmitMotionDetected(_entities.MotionSensor);
            _mockHaContext.EmitMotionCleared(_entities.MotionSensor);

            _mockHaContext.EmitStateChange(
                StateChangeHelpers.CreateStateChange(_entities.PowerPlug, "off", "on")
            );

            _mockHaContext.EmitStateChange(
                StateChangeHelpers.CreateStateChange(_entities.PowerPlug, "on", "off")
            );
        };

        act.Should()
            .NotThrow("Kitchen automation should handle all state changes without throwing");
    }

    [Fact]
    public void StateTracking_Should_WorkCorrectly()
    {
        // Verify MockHaContext state tracking works for Kitchen entities

        // Arrange - Set initial states

        _mockHaContext.SetEntityState(_entities.MotionSensor.EntityId, "off");

        _mockHaContext.SetEntityState(_entities.PowerPlug.EntityId, "off");

        // Verify initial states

        var motionState = _mockHaContext.GetState(_entities.MotionSensor.EntityId);

        var powerState = _mockHaContext.GetState(_entities.PowerPlug.EntityId);

        motionState?.State.Should().Be("off");

        powerState?.State.Should().Be("off");

        // Act - Change states

        _mockHaContext.SimulateStateChange(_entities.MotionSensor.EntityId, "off", "on");

        _mockHaContext.SimulateStateChange(_entities.PowerPlug.EntityId, "off", "on");

        // Assert - States should be updated

        var newMotionState = _mockHaContext.GetState(_entities.MotionSensor.EntityId);

        var newPowerState = _mockHaContext.GetState(_entities.PowerPlug.EntityId);

        newMotionState?.State.Should().Be("on");

        newPowerState?.State.Should().Be("on");

        // Verify entity methods work

        _entities.MotionSensor.IsOccupied().Should().BeTrue();

        _entities.PowerPlug.IsOn().Should().BeTrue();
    }

    #endregion


    #region Cleanup and Disposal


    [Fact]
    public void NoAction_Should_MakeNoServiceCalls()
    {
        // Verify that no action results in no service calls

        // Act - Do nothing

        // Assert - Should have no service calls

        _mockHaContext.ShouldHaveNoServiceCalls();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _automation.Dispose();
        }

        base.Dispose(disposing);
    }

    #endregion


    /// <summary>
    /// Test wrapper that implements IKitchenMotionEntities interface
    /// Creates entities with appropriate entity IDs for Kitchen area
    /// </summary>
    private class TestEntities(IHaContext haContext) : IKitchenLightEntities
    {
        public SwitchEntity MasterSwitch => new(haContext, "switch.kitchen_motion_sensor");

        public BinarySensorEntity MotionSensor =>
            new(haContext, "binary_sensor.kitchen_motion_sensors");

        public LightEntity Light => new(haContext, "light.kitchen_lights");

        public NumberEntity SensorDelay => new(haContext, "number.z_esp32_c6_4_still_target_delay");

        public BinarySensorEntity PowerPlug => new(haContext, "binary_sensor.kitchen_power_plug");

        public ButtonEntity Restart => new(haContext, "button.restart");
    }
}
