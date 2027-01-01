using HomeAutomation.apps.Security;
using HomeAutomation.apps.Security.Automations;

namespace HomeAutomation.Tests.Security.Automations;

public class EmptyHouseAutomationTests : AutomationTestBase<EmptyHouseAutomation>
{
    private const string HOUSE = "binary_sensor.house_occupancy";
    private const string KITCHEN = "binary_sensor.kitchen_motion_sensors";
    private const string DESK = "binary_sensor.desk_motion_sensor_occupancy";

    private readonly EmptyHouseAutomation _automation;

    public EmptyHouseAutomationTests()
    {
        HaContext.SetEntityState(HOUSE, "on");
        HaContext.SetEntityState(KITCHEN, "off");
        HaContext.SetEntityState(DESK, "off");

        _automation = new EmptyHouseAutomation(
            HaContext.CreateEntities<SecurityEntities>(),
            Logger.Object
        );

        StartAutomation(_automation);
    }

    [Fact]
    public void NoMotionFor5Minutes_Should_TurnKitchenOffAndOtherAutomationsOn()
    {
        HaContext.SimulateStateChange(HOUSE, "on", "off");

        HaContext.AdvanceTimeBySeconds(299);
        HaContext.ShouldHaveNoServiceCalls();

        HaContext.AdvanceTimeBySeconds(1);
        HaContext.ShouldHaveCalledSwitchTurnOn("switch.living_room_fan_automation");
        HaContext.ShouldHaveCalledSwitchTurnOff("switch.kitchen_motion_sensor");
        HaContext.ShouldHaveCalledLightTurnOff("light.kitchen_light_strip");
        HaContext.ShouldHaveCalledSwitchTurnOn("switch.bedroom_fan_automation");
        HaContext.ShouldHaveCalledSwitchTurnOn("switch.bedroom_motion_sensor");
        HaContext.ShouldHaveCalledSwitchTurnOn("switch.pantry_motion_sensor");
        HaContext.ShouldHaveServiceCallCount(6);
    }

    [Fact]
    public void KitchenSensorTriggers_Should_NotDelayReset()
    {
        HaContext.SimulateStateChange(HOUSE, "on", "off");
        HaContext.AdvanceTimeBySeconds(240);
        HaContext.SimulateStateChange(KITCHEN, "off", "on");

        HaContext.AdvanceTimeBySeconds(60);

        HaContext.ShouldHaveServiceCallCount(6);
    }

    [Fact]
    public void SomeoneAtDesk_Should_NotReset()
    {
        HaContext.SimulateStateChange(DESK, "off", "on");
        HaContext.SimulateStateChange(HOUSE, "on", "off");

        HaContext.AdvanceTimeBySeconds(3600);

        HaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void MotionDuringCountdown_Should_RestartIt()
    {
        HaContext.SimulateStateChange(HOUSE, "on", "off");
        HaContext.AdvanceTimeBySeconds(240);
        HaContext.SimulateStateChange(DESK, "off", "on");
        HaContext.SimulateStateChange(DESK, "on", "off");

        HaContext.AdvanceTimeBySeconds(299);
        HaContext.ShouldHaveNoServiceCalls();

        HaContext.AdvanceTimeBySeconds(1);
        HaContext.ShouldHaveServiceCallCount(6);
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
