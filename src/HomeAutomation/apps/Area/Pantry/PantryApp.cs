using HomeAutomation.apps.Area.Pantry.Automations;
using HomeAutomation.apps.Area.Pantry.Config;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Area.Pantry;

public class PantryApp(
    PantryEntities entities,
    ILiveAppConfig<PantrySettings> settings,
    IAutomationFactory automationFactory
) : AppBase<PantrySettings>(settings)
{
    protected override IEnumerable<IAutomation> CreateAutomations()
    {
        yield return entities.MotionSensor;

        yield return automationFactory.Create<LightAutomation>(entities, Settings.Light);
    }
}
