using HomeAutomation.apps.Area.Kitchen.Automations;
using HomeAutomation.apps.Area.Kitchen.Config;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Area.Kitchen;

public class KitchenApp(
    KitchenEntities entities,
    ILiveAppConfig<KitchenSettings> settings,
    IAutomationFactory automationFactory
) : AppBase<KitchenSettings>(settings)
{
    protected override IEnumerable<IAutomation> CreateAutomations()
    {
        yield return entities.MotionSensor;

        yield return automationFactory.Create<LightAutomation>(entities, Settings.Light);

        yield return automationFactory.Create<CookingAutomation>(entities, Settings.Cooking);
    }
}
