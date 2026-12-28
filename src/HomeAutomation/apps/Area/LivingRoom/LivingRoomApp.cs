using HomeAutomation.apps.Area.LivingRoom.Automations;
using HomeAutomation.apps.Area.LivingRoom.Config;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Area.LivingRoom;

public class LivingRoomApp(
    LivingRoomEntities entities,
    ILiveAppConfig<LivingRoomSettings> settings,
    ITclDisplay tclDisplay,
    IDimmingLightControllerFactory dimmingLightControllerFactory,
    IAutomationFactory automationFactory
) : AppBase<LivingRoomSettings>(settings)
{
    protected override IEnumerable<IAutomation> CreateAutomations()
    {
        yield return tclDisplay;

        yield return automationFactory.Create<FanAutomation>(entities, Settings.Fan);

        yield return automationFactory.Create<AirQualityAutomation>(entities, Settings.AirQuality);

        yield return automationFactory.Create<TabletAutomation>(entities);

        yield return entities.MotionSensor;

        yield return automationFactory.Create<LightAutomation>(
            entities,
            Settings.Light,
            dimmingLightControllerFactory.Create(entities.Light.Sensor.SensorDelay)
        );
    }
}
