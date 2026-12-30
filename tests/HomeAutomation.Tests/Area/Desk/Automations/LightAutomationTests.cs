using HomeAutomation.apps.Area.Desk;
using HomeAutomation.apps.Area.Desk.Automations;
using HomeAutomation.apps.Area.Desk.Config;

namespace HomeAutomation.Tests.Area.Desk.Automations;

/// <summary>
/// Comprehensive behavioral tests for Desk MotionAutomation using clean assertion syntax
/// Tests desk-specific motion automation with presence detection and light/display control
/// Tests only automation behavior with mocked dimming controller for proper separation of concerns
/// </summary>
public class LightAutomationTests : AutomationTestBase<LightAutomation>
{
    private MockHaContext _mockHaContext => HaContext;

    private Mock<ILogger<LightAutomation>> _mockLogger => Logger;

    private readonly DeskEntities _entities;

    private readonly LightAutomation _automation;

    public LightAutomationTests()
    {
        _entities = _mockHaContext.CreateEntities<DeskEntities>();

        _mockHaContext.SetEntityState(_entities.Display.EntityId, "on");

        _automation = new LightAutomation(_entities, CreateSettings().Light, _mockLogger.Object);

        StartAutomation(_automation, _entities.Light.MasterSwitch.EntityId);
    }

    [Fact]
    public void MotionSensor_OnToUnavailable_ShouldBeIgnored()
    {
        // Arrange - motion ON

        _mockHaContext.SimulateStateChange(_entities.Light.Presence.EntityId, "off", "on");

        _mockHaContext.ShouldHaveCalledLightTurnOn(_entities.Light.Light.EntityId);

        _mockHaContext.ClearServiceCalls();

        // Act - simulate motion sensor becoming unavailable

        _mockHaContext.SimulateStateChange(_entities.Light.Presence.EntityId, "on", "unavailable");

        // Assert

        _mockHaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void MotionSensor_OnToOff_ShouldTurnOffDisplay()
    {
        // Arrange - simulate motion detected

        _mockHaContext.SimulateStateChange(_entities.Light.Presence.EntityId, "off", "on");

        _mockHaContext.ShouldHaveCalledLightTurnOn(_entities.Light.Light.EntityId);

        _mockHaContext.ClearServiceCalls();

        // Act - simulate motion stops

        _mockHaContext.SimulateStateChange(_entities.Light.Presence.EntityId, "on", "off");

        // Assert

        _mockHaContext.ShouldHaveCalledLightTurnOff(_entities.Light.Light.EntityId);
    }

    [Fact]
    public void SalaLights_On_ShouldTurnOnLightWithHighBrightness()
    {
        _mockHaContext.SetEntityState(_entities.Light.Light.EntityId, "on");

        // Act

        _mockHaContext.SimulateStateChange(_entities.SalaLights.EntityId, "off", "on");

        _mockHaContext.ShouldNeverHaveCalledLight(_entities.Light.Light.EntityId);

        _mockHaContext.AdvanceTimeByMilliseconds(1);

        // Assert

        _mockHaContext.ShouldHaveCalledLightTurnOn(_entities.Light.Light.EntityId, 230);
    }

    [Fact]
    public void SalaLights_Off_ShouldTurnOnLightWithLowBrightness()
    {
        _mockHaContext.SetEntityState(_entities.Light.Light.EntityId, "on");

        // Act

        _mockHaContext.SimulateStateChange(_entities.SalaLights.EntityId, "on", "off");

        _mockHaContext.ShouldNeverHaveCalledLight(_entities.Light.Light.EntityId);

        _mockHaContext.AdvanceTimeByMilliseconds(1);

        // Assert

        _mockHaContext.ShouldHaveCalledLightTurnOn(_entities.Light.Light.EntityId, 125);
    }

    [Fact]
    public void MotionSensor_ShouldNotToggleLight_WhenMonitorIsOff()
    {
        _mockHaContext.SetEntityState(_entities.Display.EntityId, "off");

        // Act

        _mockHaContext.SimulateStateChange(_entities.Light.Presence.EntityId, "off", "on");

        // Assert

        _mockHaContext.ShouldHaveNoServiceCalls();
    }

    [Theory]
    [InlineData("HDMI 1", 60)]
    [InlineData("HDMI 3", 20)]
    public void MonitorSource_ShouldSetSensorDelay(string source, int delay)
    {
        _mockHaContext.SimulateStateChange(_entities.Display.EntityId, "on", "on", new { source });

        _mockHaContext
            .GetServiceCalls("number")
            .Should()
            .ContainSingle()
            .Which.Data!.ToString()
            .Should()
            .Contain($"{delay}");
    }

    [Theory]
    [InlineData("on", "off", HaIdentity.DANIEL_RODRIGUEZ)]
    [InlineData("on", "off", HaIdentity.MANUAL)]
    public void ScreenOff_ByHand_ShouldDisableAutomation(string from, string to, string userId)
    {
        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, "on");

        ChangeScreen(from, to, userId, afterTvPower: TimeSpan.FromMinutes(5));

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.Light.MasterSwitch.EntityId);
    }

    [Theory]
    [InlineData("on", "off", HaIdentity.DANIEL_RODRIGUEZ, "on")]
    [InlineData("on", "off", HaIdentity.MANUAL, "on")]
    [InlineData("off", "on", HaIdentity.MANUAL, "off")]
    [InlineData("off", "on", HaIdentity.MANUAL, "on")]
    public void ScreenChange_WithTheTvPower_ShouldLeaveAutomationAlone(
        string from,
        string to,
        string userId,
        string presence
    )
    {
        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, presence);

        ChangeScreen(from, to, userId, afterTvPower: TimeSpan.FromMilliseconds(8));

        _mockHaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void TvTurnsOff_WhileAutomationIsOff_ShouldEnableAutomation()
    {
        _mockHaContext.SetEntityState(_entities.Light.MasterSwitch.EntityId, "off");

        _mockHaContext.SimulateStateChange(_entities.Display.EntityId, "on", "off");

        _mockHaContext.ShouldHaveCalledSwitchTurnOn(_entities.Light.MasterSwitch.EntityId);
    }

    [Theory]
    [InlineData("on", "off", "on")]
    [InlineData("off", "on", "off")]
    [InlineData("unavailable", "off", "off")]
    public void OtherTvChange_ShouldLeaveAutomationAlone(string from, string to, string master)
    {
        _mockHaContext.SetEntityState(_entities.Light.MasterSwitch.EntityId, master);

        _mockHaContext.SimulateStateChange(_entities.Display.EntityId, from, to);

        _mockHaContext.GetServiceCalls("switch").Should().BeEmpty();
    }

    [Theory]
    [InlineData("on")]
    [InlineData("off")]
    public void AutomationEnabled_WhileTvIsOff_ShouldNotTouchTheTv(string presence)
    {
        _mockHaContext.SetEntityState(_entities.Display.EntityId, "off");
        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, presence);

        _mockHaContext.SimulateStateChange(_entities.Light.MasterSwitch.EntityId, "off", "on");

        _mockHaContext.ShouldNeverHaveCalledLight(_entities.Light.Light.EntityId);
    }

    [Fact]
    public void AutomationEnabled_WhileTvIsOn_ShouldFollowPresence()
    {
        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, "on");

        _mockHaContext.SimulateStateChange(_entities.Light.MasterSwitch.EntityId, "off", "on");

        _mockHaContext.ShouldHaveCalledLightTurnOn(_entities.Light.Light.EntityId);
    }

    private void ChangeScreen(string from, string to, string userId, TimeSpan afterTvPower)
    {
        var tvChanged = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        _mockHaContext.SetEntityState(_entities.Display.EntityId, to);
        _mockHaContext.SetEntityLastChanged(_entities.Display.EntityId, tvChanged);
        _mockHaContext.SetEntityState(_entities.Light.Light.EntityId, to);
        _mockHaContext.EmitStateChange(
            new StateChange(
                _entities.Light.Light,
                new EntityState { State = from },
                new EntityState
                {
                    State = to,
                    LastChanged = tvChanged + afterTvPower,
                    Context = new Context { UserId = userId },
                }
            )
        );
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _automation.Dispose();
        }

        base.Dispose(disposing);
    }

    private static DeskSettings CreateSettings() => new() { Light = TestAreaSettings.DeskLight };
}
