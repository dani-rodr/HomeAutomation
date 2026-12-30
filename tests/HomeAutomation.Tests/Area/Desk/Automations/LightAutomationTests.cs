using HomeAutomation.apps.Area.Desk;
using HomeAutomation.apps.Area.Desk.Automations;
using HomeAutomation.apps.Area.Desk.Config;
using HomeAutomation.apps.Common.Interface;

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

    private readonly Mock<ILgDisplay> _mockLgDisplay;

    private readonly DeskEntities _entities;

    private readonly LightAutomation _automation;

    private Subject<string> _sourceChangeSubject = new();

    public LightAutomationTests()
    {
        _mockLgDisplay = new Mock<ILgDisplay>();

        _mockLgDisplay.Setup(m => m.IsShowingPc).Returns(true);

        _mockLgDisplay.Setup(m => m.IsOff()).Returns(false);

        _mockLgDisplay.Setup(m => m.OnSourceChange()).Returns(_sourceChangeSubject.AsObservable());

        _entities = _mockHaContext.CreateEntities<DeskEntities>();

        _automation = new LightAutomation(
            _entities,
            CreateSettings().Light,
            _mockLgDisplay.Object,
            _mockLogger.Object
        );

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
        _mockLgDisplay.Setup(m => m.IsOff()).Returns(true);

        // Act

        _mockHaContext.SimulateStateChange(_entities.Light.Presence.EntityId, "off", "on");

        // Assert

        _mockHaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void ScreenOff_ByHand_ShouldDisableAutomation()
    {
        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, "on");

        _mockHaContext.SimulateStateChange(
            _entities.Light.Light.EntityId,
            "on",
            "off",
            HaIdentity.DANIEL_RODRIGUEZ
        );

        _mockHaContext.ShouldHaveCalledSwitchTurnOff(_entities.Light.MasterSwitch.EntityId);
    }

    [Theory]
    [InlineData("on", "unavailable", HaIdentity.DANIEL_RODRIGUEZ)]
    [InlineData("unavailable", "on", HaIdentity.MANUAL)]
    public void TvPowerChange_ShouldNotCountAsScreenChangeByHand(
        string from,
        string to,
        string userId
    )
    {
        // The light is unavailable while the TV is off
        _mockHaContext.SetEntityState(_entities.Light.Presence.EntityId, "off");
        _mockHaContext.ClearServiceCalls();

        _mockHaContext.SimulateStateChange(_entities.Light.Light.EntityId, from, to, userId);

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

    private static DeskSettings CreateSettings() => new() { Light = TestAreaSettings.DeskLight };
}
