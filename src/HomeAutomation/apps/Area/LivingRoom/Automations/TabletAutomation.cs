namespace HomeAutomation.apps.Area.LivingRoom.Automations;

public class TabletAutomation(
    LivingRoomEntities entities,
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
            entities.TabletBatteryLevel.OnChanges().Subscribe(_ => ApplyChargingLogic()),
            entities.Light.Light.OnTurnedOn().Subscribe(_ => SetBrightness(BRIGHT_SCREEN)),
            entities.Light.Light.OnTurnedOff().Subscribe(_ => SetBrightness(DIM_SCREEN)),
        ];

    private void ApplyChargingLogic()
    {
        if (entities.TabletBatteryLevel.State >= HIGH_BATTERY)
        {
            entities.TabletCharger.TurnOff();
        }
        else if (entities.TabletBatteryLevel.State <= LOW_BATTERY)
        {
            entities.TabletCharger.TurnOn();
        }
    }

    private void SetBrightness(int level) =>
        notificationServices.NotifyMiPad(
            "command_screen_brightness_level",
            new { command = level }
        );
}
