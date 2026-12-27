using HomeAutomation.apps.Area.Kitchen.Automations;
using HomeAutomation.apps.Area.Kitchen.Automations.Entities;
using HomeAutomation.apps.Area.Kitchen.Config;
using HomeAutomation.apps.Area.Kitchen.Devices;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Area.Kitchen;

public class KitchenApp(
    IKitchenLightEntities motionEntities,
    ICookingEntities cookingEntities,
    ILiveAppConfig<KitchenSettings> settings,
    MotionSensor motionSensor,
    IAutomationFactory automationFactory
) : AppBase<KitchenSettings>(settings)
{
    protected override IEnumerable<IAutomation> CreateAutomations()
    {
        yield return motionSensor;

        yield return automationFactory.Create<LightAutomation>(motionEntities, Settings.Light);

        yield return automationFactory.Create<CookingAutomation>(cookingEntities, Settings.Cooking);
    }
}
