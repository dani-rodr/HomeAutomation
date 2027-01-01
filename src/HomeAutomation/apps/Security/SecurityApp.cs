using HomeAutomation.apps.Common.Settings;
using HomeAutomation.apps.Security.Automations;
using HomeAutomation.apps.Security.Config;

namespace HomeAutomation.apps.Security;

public class SecurityApp(
    SecurityEntities entities,
    INotificationServices notificationServices,
    IEventHandler eventHandler,
    IPersonControllerFactory personControllerFactory,
    ILiveAppConfig<SecuritySettings> settings,
    IAutomationFactory automationFactory
) : AppBase<SecuritySettings>(settings)
{
    protected override IEnumerable<IAutomation> CreateAutomations()
    {
        var danielController = personControllerFactory.Create(
            entities.Daniel with
            {
                MinimumAbsenceSeconds = Settings.Presence.DanielMinimumAbsenceSeconds,
            }
        );
        var athenaController = personControllerFactory.Create(
            entities.Athena with
            {
                MinimumAbsenceSeconds = Settings.Presence.AthenaMinimumAbsenceSeconds,
            }
        );

        yield return danielController;
        yield return athenaController;
        yield return automationFactory.Create<AccessControlAutomation>(
            new IPersonController[] { danielController, athenaController },
            entities
        );
        yield return automationFactory.Create<LockAutomation>(
            entities,
            notificationServices,
            eventHandler
        );
        yield return automationFactory.Create<EmptyHouseAutomation>(entities);
    }
}
