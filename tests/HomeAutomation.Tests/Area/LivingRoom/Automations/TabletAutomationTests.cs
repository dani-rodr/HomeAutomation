using HomeAutomation.apps.Area.LivingRoom;
using HomeAutomation.apps.Area.LivingRoom.Automations;
using HomeAutomation.apps.Common.Interface;

namespace HomeAutomation.Tests.Area.LivingRoom.Automations;

public class TabletAutomationTests : AutomationTestBase<TabletAutomation>
{
    private readonly LivingRoomEntities _entities;
    private readonly TabletAutomation _automation;
    private readonly Mock<INotificationServices> _notifications = new();

    public TabletAutomationTests()
    {
        _entities = HaContext.CreateEntities<LivingRoomEntities>();
        _automation = new TabletAutomation(_entities, _notifications.Object, Logger.Object);

        StartAutomation(_automation);
        _notifications.Invocations.Clear();
    }

    [Theory]
    [InlineData("80")]
    [InlineData("95")]
    public void HighBattery_Should_TurnOffCharger(string level)
    {
        HaContext.SimulateStateChange(_entities.TabletBatteryLevel.EntityId, "79", level);

        HaContext.ShouldHaveCalledSwitchTurnOff(_entities.TabletCharger.EntityId);
    }

    [Theory]
    [InlineData("30")]
    [InlineData("5")]
    public void LowBattery_Should_TurnOnCharger(string level)
    {
        HaContext.SimulateStateChange(_entities.TabletBatteryLevel.EntityId, "31", level);

        HaContext.ShouldHaveCalledSwitchTurnOn(_entities.TabletCharger.EntityId);
    }

    [Theory]
    [InlineData("31")]
    [InlineData("79")]
    [InlineData("unavailable")]
    public void OtherBatteryLevels_Should_LeaveChargerAlone(string level)
    {
        HaContext.SimulateStateChange(_entities.TabletBatteryLevel.EntityId, "50", level);

        HaContext.ShouldHaveNoServiceCalls();
    }

    [Theory]
    [InlineData("off", "on", 255)]
    [InlineData("on", "off", 50)]
    public void RoomLightsChanged_Should_SetTabletBrightness(
        string oldState,
        string newState,
        int brightness
    )
    {
        HaContext.SimulateStateChange(_entities.Light.Light.EntityId, oldState, newState);

        _notifications.Verify(
            n =>
                n.NotifyMiPad(
                    "command_screen_brightness_level",
                    It.Is<object>(data => data.ToString() == $"{{ command = {brightness} }}"),
                    null
                ),
            Times.Once
        );
        _notifications.VerifyNoOtherCalls();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _automation.Dispose();
        }

        base.Dispose(disposing);
    }
}
