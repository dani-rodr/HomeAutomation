using HomeAutomation.apps.Area.Bedroom.Config;
using HomeAutomation.apps.Area.Desk.Config;
using HomeAutomation.apps.Area.Kitchen.Config;
using HomeAutomation.apps.Area.LivingRoom.Config;

namespace HomeAutomation.Tests.Infrastructure;

/// <summary>
/// Fixed settings for automation tests, independent of the values tuned in the YAML files.
/// </summary>
public static class TestAreaSettings
{
    public static ClimateAutomationSettings ClimateAutomation =>
        new()
        {
            MasterSwitchReenableWhenNoMotionHours = 1,
            MasterSwitchReenableAfterOffHours = 8,
            DoorOpenReapplyMinutes = 5,
            MotionOccupiedReapplyMinutes = 5,
            MotionClearedReapplyMinutes = 10,
            HouseVacantTurnOffMinutes = 30,
            HouseReturnMinVacantMinutes = 20,
            ResetScheduleCron = "0 0 * * *",
        };

    public static DeskLightSettings DeskLight =>
        new()
        {
            LongSensorDelaySeconds = 60,
            ShortSensorDelaySeconds = 20,
            BrightnessWhenSalaOn = 230,
            BrightnessWhenSalaOff = 125,
        };

    public static KitchenLightSettings KitchenLight =>
        new()
        {
            SensorWaitSeconds = 20,
            SensorActiveDelayValue = 20,
            SensorInactiveDelayValue = 3,
            MotionOnDelaySeconds = 1,
        };

    public static LivingRoomLightSettings LivingRoomLight =>
        new()
        {
            SensorWaitSeconds = 30,
            SensorActiveDelayValue = 45,
            SensorInactiveDelayValue = 1,
            DimmingBrightnessPct = 80,
            DimmingDelaySeconds = 15,
            TvOffMasterSwitchReenableMinutes = 30,
            KitchenOccupancyDelaySeconds = 10,
        };

    public static LivingRoomFanSettings LivingRoomFan =>
        new() { MotionOnDelaySeconds = 3, MotionOffDelayMinutes = 1 };
}
