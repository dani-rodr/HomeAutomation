using HomeAutomation.apps.Area.Desk;
using HomeAutomation.apps.Area.Desk.Automations;
using HomeAutomation.apps.Common.Interface;

namespace HomeAutomation.Tests.Area.Desk.Automations;

public class DisplayAutomationTests : AutomationTestBase<DisplayAutomation>
{
    private readonly Mock<IDesktop> _desktop = new();
    private readonly Subject<bool> _desktopStateChanges = new();
    private readonly Subject<bool> _showRequests = new();
    private readonly Subject<bool> _hideRequests = new();
    private readonly DeskEntities _entities;
    private readonly DisplayAutomation _automation;

    public DisplayAutomationTests()
    {
        _desktop.Setup(x => x.StateChanges()).Returns(_desktopStateChanges);
        _desktop.Setup(x => x.OnShowRequested()).Returns(_showRequests);
        _desktop.Setup(x => x.OnHideRequested()).Returns(_hideRequests);

        _entities = HaContext.CreateEntities<DeskEntities>();
        HaContext.SetEntityState(_entities.Display.EntityId, HaEntityStates.OFF);

        _automation = new DisplayAutomation(
            _entities,
            _desktop.Object,
            new Services(HaContext),
            Logger.Object
        );
        StartAutomation(_automation, _entities.Light.MasterSwitch.EntityId);
    }

    [Theory]
    [InlineData("65", true)]
    [InlineData("80", false)]
    public void MonitorBrightness_ShouldShowOnItsLight(string backlight, bool changes)
    {
        HaContext.SetServiceResponse(
            "webostv",
            "command",
            DisplayAutomation.ReadSettingsCommand,
            new Dictionary<string, object>
            {
                [_entities.DisplayRemote.EntityId] = new { settings = new { backlight } },
            }
        );
        HaContext.SetEntityState(_entities.Light.Light.EntityId, HaEntityStates.ON);
        HaContext.SetEntityAttributes(_entities.Light.Light.EntityId, new { brightness = 204 });

        HaContext.AdvanceTimeByMinutes(5);

        HaContext
            .GetServiceCalls("light")
            .Select(c => ((LightTurnOnParameters)c.Data!).BrightnessPct)
            .Should()
            .Equal(changes ? [65L] : []);
    }

    [Fact]
    public void MonitorOff_ShouldNotBeAskedForItsBrightness()
    {
        HaContext.SetEntityState(_entities.Light.Light.EntityId, HaEntityStates.OFF);

        HaContext.AdvanceTimeByMinutes(5);

        HaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void DesktopTurnsOn_ShouldShowPc()
    {
        _desktopStateChanges.OnNext(true);

        ShouldHaveShownPc();
    }

    [Fact]
    public void ShowPcEvent_ShouldShowPc()
    {
        _showRequests.OnNext(true);

        ShouldHaveShownPc();
    }

    [Fact]
    public void DesktopTurnsOff_ShouldTurnOffDisplay()
    {
        _desktopStateChanges.OnNext(false);

        HaContext.ShouldHaveCalledMediaPlayerTurnOff(_entities.Display.EntityId);
    }

    [Fact]
    public void HidePcEvent_ShouldTurnOffDisplay_AndDesktop()
    {
        _hideRequests.OnNext(true);

        HaContext.ShouldHaveCalledMediaPlayerTurnOff(_entities.Display.EntityId);
        _desktop.Verify(x => x.TurnOff(), Times.Once);
    }

    [Fact]
    public void DesktopStartsTv_AtEmptyDesk_ShouldTurnOffScreenAfterSourceSwitch()
    {
        HaContext.SetEntityState(_entities.Light.Presence.EntityId, HaEntityStates.OFF);

        StartTvWithDesktop(tvDelaySeconds: 10);

        HaContext.AdvanceTimeByMilliseconds(2999);
        HaContext.ShouldHaveNoServiceCalls();
        HaContext.AdvanceTimeByMilliseconds(1);
        HaContext.ShouldHaveCalledLightTurnOff(_entities.Light.Light.EntityId);
    }

    [Fact]
    public void DesktopStartsTv_WhileSomeoneIsThere_ShouldKeepScreenOn()
    {
        HaContext.SetEntityState(_entities.Light.Presence.EntityId, HaEntityStates.OFF);
        StartTvWithDesktop(tvDelaySeconds: 10);

        // Sat down while the TV was starting
        HaContext.SetEntityState(_entities.Light.Presence.EntityId, HaEntityStates.ON);
        HaContext.AdvanceTimeBySeconds(10);

        HaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void DesktopStartsTv_WithMotionAutomationOff_ShouldKeepScreenOn()
    {
        HaContext.SetEntityState(_entities.Light.Presence.EntityId, HaEntityStates.OFF);
        HaContext.SimulateStateChange(_entities.Light.MasterSwitch.EntityId, "on", "off");

        StartTvWithDesktop(tvDelaySeconds: 10);
        HaContext.AdvanceTimeBySeconds(10);

        HaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void TvTurnedOnWithoutDesktop_ShouldKeepScreenOn()
    {
        HaContext.SetEntityState(_entities.Light.Presence.EntityId, HaEntityStates.OFF);

        HaContext.SimulateStateChange(_entities.Display.EntityId, "off", "on");
        HaContext.AdvanceTimeBySeconds(10);

        HaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void TvTurnedOnLongAfterDesktop_ShouldKeepScreenOn()
    {
        HaContext.SetEntityState(_entities.Light.Presence.EntityId, HaEntityStates.OFF);

        StartTvWithDesktop(tvDelaySeconds: 61);
        HaContext.AdvanceTimeBySeconds(10);

        HaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void DesktopTurnsOffAgain_ShouldForgetTheScreen()
    {
        HaContext.SetEntityState(_entities.Light.Presence.EntityId, HaEntityStates.OFF);
        StartTvWithDesktop(tvDelaySeconds: 10);

        _desktopStateChanges.OnNext(false);
        HaContext.ClearServiceCalls();
        HaContext.AdvanceTimeBySeconds(10);

        HaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void Disposed_ShouldNotReactToDesktop()
    {
        _automation.Dispose();

        _desktopStateChanges.OnNext(true);
        _showRequests.OnNext(true);
        _hideRequests.OnNext(true);

        HaContext.ShouldHaveNoServiceCalls();
        _desktop.Verify(x => x.TurnOff(), Times.Never);
    }

    private void ShouldHaveShownPc() =>
        HaContext.ShouldHaveCalledMediaPlayerSelectSource(_entities.Display.EntityId, "HDMI 1");

    private void StartTvWithDesktop(int tvDelaySeconds)
    {
        _desktopStateChanges.OnNext(true);
        HaContext.AdvanceTimeBySeconds(tvDelaySeconds);
        HaContext.ClearServiceCalls();
        HaContext.SimulateStateChange(_entities.Display.EntityId, "off", "on");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _automation.Dispose();
            _desktopStateChanges.Dispose();
            _showRequests.Dispose();
            _hideRequests.Dispose();
        }

        base.Dispose(disposing);
    }
}
