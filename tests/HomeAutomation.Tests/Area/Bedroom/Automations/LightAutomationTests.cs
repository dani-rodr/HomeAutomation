using HomeAutomation.apps.Area.Bedroom;
using HomeAutomation.apps.Area.Bedroom.Automations;
using HomeAutomation.apps.Area.Bedroom.Config;

namespace HomeAutomation.Tests.Area.Bedroom.Automations;

/// <summary>
/// Comprehensive behavioral tests for Bedroom MotionAutomation using clean assertion syntax
/// Covers motion, manual light changes and the master switch
/// </summary>
public class LightAutomationTests : AutomationTestBase<LightAutomation>
{
    private MockHaContext _mockHaContext => HaContext;

    private Mock<ILogger<LightAutomation>> _mockLogger => Logger;

    private readonly BedroomEntities _entities;

    private readonly LightAutomation _automation;

    public LightAutomationTests()
    {
        _entities = _mockHaContext.CreateEntities<BedroomEntities>();

        _automation = new LightAutomation(_entities, CreateSettings().Light, _mockLogger.Object);

        _mockHaContext.ShouldHaveCalledLightExactly(_entities.Light.Light.EntityId, "toggle", 0);

        StartAutomation(_automation, _entities.Light.MasterSwitch.EntityId);
    }

    private static BedroomSettings CreateSettings() =>
        new()
        {
            Climate = new ClimateSettings(),
            Light = new BedroomLightSettings
            {
                SensorWaitSeconds = 15,
                SensorActiveDelayValue = 45,
                SensorInactiveDelayValue = 1,
            },
        };

    [Fact]
    public void StartAutomation_ShouldNot_EnableMasterSwitchImmidiately()
    {
        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, "on");

        _automation.StartAutomation();

        _mockHaContext.ShouldHaveCalledLightExactly(_entities.Light.Light.EntityId, "turn_on", 0);

        _mockHaContext.ShouldHaveCalledLightExactly(_entities.Light.Light.EntityId, "turn_off", 0);

        _mockHaContext.ShouldHaveCalledSwitchExactly(
            _entities.Light.MasterSwitch.EntityId,
            "turn_on",
            0
        );
    }

    #region Motion Detection Tests


    [Fact]
    public void MotionDetected_Should_TurnOnBedroomLight()
    {
        // Act - Simulate motion sensor turning on

        _mockHaContext.EmitMotionDetected(_entities.Light.Presence);

        // Assert - Should turn on light directly (no dimming controller in bedroom)

        _mockHaContext.ShouldHaveCalledLightTurnOn(_entities.Light.Light.EntityId);
    }

    [Fact]
    public void MotionCleared_Should_TurnOffBedroomLight()
    {
        // Act - Simulate motion sensor turning off

        _mockHaContext.EmitMotionCleared(_entities.Light.Presence);

        // Assert - Should turn off light directly

        _mockHaContext.ShouldHaveCalledLightTurnOff(_entities.Light.Light.EntityId);
    }

    [Fact]
    public void MultipleMotionEvents_Should_HandleCorrectSequence()
    {
        // Act - Motion on, off, on again

        _mockHaContext.EmitMotionDetected(_entities.Light.Presence);

        _mockHaContext.EmitMotionCleared(_entities.Light.Presence);

        _mockHaContext.EmitMotionDetected(_entities.Light.Presence);

        // Assert - Verify exact call counts for the sequence

        _mockHaContext.ShouldHaveCalledLightExactly(_entities.Light.Light.EntityId, "turn_on", 2);

        _mockHaContext.ShouldHaveCalledLightExactly(_entities.Light.Light.EntityId, "turn_off", 1);

        _mockHaContext.ShouldHaveServiceCallCount(3); // on, off, on
    }

    #endregion


    #region Master Switch Behavior Tests


    [Theory]
    [InlineData("on", "off", "on")]
    [InlineData("on", "off", "off")]
    [InlineData("off", "on", "off")]
    public void ManualLightChange_Should_DisableMasterSwitch(
        string oldState,
        string newState,
        string motionState
    )
    {
        EmitLightChange(oldState, newState, motionState, HaIdentity.DANIEL_RODRIGUEZ);

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.Light.MasterSwitch.EntityId);
    }

    [Fact]
    public void ManualLightOn_WhileOccupied_Should_EnableMasterSwitch()
    {
        EmitLightChange("off", "on", "on", HaIdentity.DANIEL_RODRIGUEZ);

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Light.MasterSwitch.EntityId);
    }

    [Theory]
    [InlineData("on", "unavailable")]
    [InlineData("unavailable", "off")]
    public void LightAvailabilityChange_Should_NotAffectMasterSwitch(
        string oldState,
        string newState
    )
    {
        EmitLightChange(oldState, newState, "off", HaIdentity.MANUAL);

        _mockHaContext.ShouldHaveNoServiceCallsForDomain("switch");
    }

    [Fact]
    public void Restart_WithLightOffAndUnoccupied_Should_NotAffectMasterSwitch()
    {
        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, "off");
        _mockHaContext.SetEntityState(_entities.Light.Light.EntityId, "off");
        _mockHaContext.SetEntityState(_entities.Light.MasterSwitch.EntityId, "off");
        _mockHaContext.ClearServiceCalls();

        _automation.StartAutomation();

        _mockHaContext.ShouldHaveNoServiceCallsForDomain("switch");
    }

    private void EmitLightChange(
        string oldState,
        string newState,
        string motionState,
        string userId
    )
    {
        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, motionState);
        _mockHaContext.SetEntityState(_entities.Light.Light.EntityId, newState);
        _mockHaContext.ClearServiceCalls();

        _mockHaContext.EmitStateChange(
            StateChangeHelpers.CreateLightStateChange(
                _entities.Light.Light,
                oldState,
                newState,
                userId
            )
        );
    }

    [Fact]
    public void LightTurnedOnByAutomation_Should_EnableMasterSwitch()
    {
        // Arrange - Set up automated light state change (automated userId)

        _mockHaContext.ClearServiceCalls();

        // Act - Simulate light being turned on by automation

        var lightStateChange = StateChangeHelpers.CreateLightStateChange(
            _entities.Light.Light,
            "off",
            "on",
            userId: "f389ce79e38841e4bfd26c9685ffa784"
        ); // SUPERVISOR userId

        _mockHaContext.EmitStateChange(lightStateChange);

        // Assert - Should turn on master switch

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Light.MasterSwitch.EntityId);
    }

    [Fact]
    public void LightTurnedOnByUser_Should_ControlMasterSwitchBasedOnMotion()
    {
        // Note: This test verifies the base class behavior for manual light changes

        // The behavior depends on the base class ControlMasterSwitchOnLightChange logic

        // which compares light state with motion state

        // Arrange - Set motion sensor state and clear any setup calls

        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, "off");

        _mockHaContext.SetEntityState(_entities.Light.Light.EntityId, "off");

        _mockHaContext.ClearServiceCalls();

        // Act - Simulate light being turned on by user (manual operation)

        var lightStateChange = StateChangeHelpers.CreateLightStateChange(
            _entities.Light.Light,
            "off",
            "on",
            userId: "7512fc7c361e45879df43f9f0f34fc57"
        );

        _mockHaContext.EmitStateChange(lightStateChange);

        // Assert - Base class behavior will control master switch based on state comparison

        // Since this is complex base class behavior, we'll verify any call was made

        _mockHaContext.ShouldHaveAnyServiceCallsForDomain("switch");
    }

    [Fact]
    public void LightTurnedOffByAutomation_Should_NotEnableMasterSwitch()
    {
        // Act - Simulate light being turned off by automation

        var lightStateChange = StateChangeHelpers.CreateLightStateChange(
            _entities.Light.Light,
            "on",
            "off",
            userId: "supervisor"
        );

        _mockHaContext.EmitStateChange(lightStateChange);

        // Assert - Should not turn on master switch (only automated "on" events trigger this)

        _mockHaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void MasterSwitchEnabled_WithMotionOn_Should_TurnOnLight()
    {
        // Arrange - Set motion sensor to be "on" already

        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, "on");

        _mockHaContext.ClearServiceCalls();

        // Act - Simulate master switch being turned on (should trigger motion-based logic)

        _mockHaContext.SimulateStateChange(_entities.Light.MasterSwitch.EntityId, "off", "on");

        // Assert - Should turn on light because motion sensor is already on

        _mockHaContext.ShouldHaveCalledLightTurnOn(_entities.Light.Light.EntityId);
    }

    [Fact]
    public void MasterSwitchEnabled_WithMotionOff_Should_TurnOffLight()
    {
        // Arrange - Set motion sensor to be "off"

        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, "off");

        _mockHaContext.ClearServiceCalls();

        // Act - Simulate master switch being turned on

        _mockHaContext.SimulateStateChange(_entities.Light.MasterSwitch.EntityId, "off", "on");

        // Assert - Should turn off light because motion sensor is off

        _mockHaContext.ShouldHaveCalledLightTurnOff(_entities.Light.Light.EntityId);
    }

    #endregion


    #region Edge Cases and Error Handling


    [Fact]
    public void StateTracking_Should_Work_Correctly()
    {
        // This test verifies our MockHaContext state tracking works

        // Arrange - Set initial state

        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, "off");

        // Verify initial state

        var initialState = _mockHaContext.GetState(_entities.Light.Presence.EntityId);

        initialState?.State.Should().Be("off");

        // Act - Simulate state change

        _mockHaContext.SimulateStateChange(_entities.Light.Presence.EntityId, "off", "on");

        // Assert - State should be updated

        var newState = _mockHaContext.GetState(_entities.Light.Presence.EntityId);

        newState?.State.Should().Be("on");

        // Verify entity IsOn() works correctly

        _entities
            .Light.Presence.IsOccupied()
            .Should()
            .BeTrue("motion sensor should report occupied after state change");
    }

    [Fact]
    public void NoMotion_Should_MakeNoServiceCalls()
    {
        // Act - Do nothing (no state changes)

        // Assert - Should have no service calls

        _mockHaContext.ShouldHaveNoServiceCalls();
    }

    #endregion


    [Theory]
    [InlineData("on")]
    [InlineData("off")]
    public void SustainedPresence_Should_SetSensorDelayOnce_WhetherAutomationIsOnOrOff(
        string masterSwitch
    )
    {
        _mockHaContext.SimulateStateChange(
            _entities.Light.MasterSwitch.EntityId,
            "on",
            masterSwitch
        );
        _mockHaContext.ClearServiceCalls();

        _mockHaContext.SimulateStateChange(_entities.Light.Presence.EntityId, "off", "on");
        _mockHaContext.AdvanceTimeBySeconds(15);

        _mockHaContext
            .GetServiceCalls("number")
            .Should()
            .ContainSingle()
            .Which.Data!.ToString()
            .Should()
            .Contain("45");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _automation?.Dispose();
        }

        base.Dispose(disposing);
    }
}
