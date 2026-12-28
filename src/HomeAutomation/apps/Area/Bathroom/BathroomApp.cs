using HomeAutomation.apps.Area.Bathroom.Automations;
using HomeAutomation.apps.Area.Bathroom.Config;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Area.Bathroom;

public class BathroomApp(
    BathroomEntities entities,
    ILiveAppConfig<BathroomSettings> settings,
    IDimmingLightControllerFactory dimmingLightControllerFactory,
    IAutomationFactory automationFactory
) : AppBase<BathroomSettings>(settings)
{
    protected override IEnumerable<IAutomation> CreateAutomations()
    {
        yield return entities.MotionSensor;

        yield return automationFactory.Create<LightAutomation>(
            entities,
            Settings.Light,
            dimmingLightControllerFactory.Create(entities.Light.Sensor.SensorDelay)
        );
    }
}
