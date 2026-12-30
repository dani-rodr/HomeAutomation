using HomeAutomation.apps.Area.Desk.Automations;
using HomeAutomation.apps.Area.Desk.Config;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Area.Desk;

public class DeskApp(
    DeskEntities entities,
    ILiveAppConfig<DeskSettings> settings,
    IDesktop desktop,
    IAutomationFactory automationFactory
) : AppBase<DeskSettings>(settings)
{
    protected override IEnumerable<IAutomation> CreateAutomations()
    {
        yield return desktop;

        yield return entities.MotionSensor;

        yield return automationFactory.Create<LightAutomation>(entities, Settings.Light);

        yield return automationFactory.Create<DisplayAutomation>(entities, desktop);
    }
}
