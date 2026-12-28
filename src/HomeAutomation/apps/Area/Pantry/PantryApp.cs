using HomeAutomation.apps.Area.Pantry.Automations;
using HomeAutomation.apps.Area.Pantry.Config;
using HomeAutomation.apps.Area.Pantry.Devices;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Area.Pantry;

public class PantryApp(
    PantryDevices devices,
    MotionSensor motionSensor,
    ILiveAppConfig<PantrySettings> settings,
    IAutomationFactory automationFactory
) : AppBase<PantrySettings>(settings)
{
    protected override IEnumerable<IAutomation> CreateAutomations()
    {
        yield return motionSensor;

        yield return automationFactory.Create<LightAutomation>(devices, Settings.Light);
    }
}
