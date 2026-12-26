using HomeAutomation.apps.Area.LivingRoom.Automations.Entities;

namespace HomeAutomation.apps.Area.LivingRoom.Automations;

public class TabletAutomation(
    ITabletEntities entities,
    INotificationServices notificationServices,
    ILogger<TabletAutomation> logger
) : AutomationBase(logger)
{
    private const int HIGH_BATTERY = 80;
    private const int LOW_BATTERY = 30;
    private const int BRIGHT_SCREEN = 255;
    private const int DIM_SCREEN = 50;

    protected override IEnumerable<IDisposable> GetAutomations() =>
        [
            entities.BatteryLevel.OnChanges().Subscribe(_ => ApplyChargingLogic()),
            entities.RoomLights.OnTurnedOn().Subscribe(_ => SetBrightness(BRIGHT_SCREEN)),
            entities.RoomLights.OnTurnedOff().Subscribe(_ => SetBrightness(DIM_SCREEN)),
        ];

    private void ApplyChargingLogic()
    {
        if (entities.BatteryLevel.State >= HIGH_BATTERY)
        {
            entities.Charger.TurnOff();
        }
        else if (entities.BatteryLevel.State <= LOW_BATTERY)
        {
            entities.Charger.TurnOn();
        }
    }

    private void SetBrightness(int level) =>
        notificationServices.NotifyMiPad(
            "command_screen_brightness_level",
            new { command = level }
        );
}
