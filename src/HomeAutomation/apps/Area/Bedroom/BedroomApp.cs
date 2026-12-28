using HomeAutomation.apps.Area.Bedroom.Automations;
using HomeAutomation.apps.Area.Bedroom.Config;
using HomeAutomation.apps.Area.Bedroom.Services.Schedulers;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Area.Bedroom;

public class BedroomApp(
    BedroomEntities entities,
    ILiveAppConfig<BedroomSettings> settings,
    IClimateAutomationScheduler climateAutomationScheduler,
    IAutomationFactory automationFactory
) : AppBase<BedroomSettings>(settings)
{
    protected override IEnumerable<IAutomation> CreateAutomations()
    {
        yield return entities.MotionSensor;

        yield return automationFactory.Create<LightAutomation>(entities, Settings.Light);

        yield return automationFactory.Create<FanAutomation>(entities);

        yield return automationFactory.Create<ClimateAutomation>(
            entities,
            climateAutomationScheduler
        );
    }
}
