using HomeAutomation.apps.Security.Automations;

namespace HomeAutomation.apps.Security;

public class SecurityApp(
    SecurityEntities entities,
    INotificationServices notificationServices,
    IEventHandler eventHandler,
    IPersonControllerFactory personControllerFactory,
    IAppConfig<NoAppSettings> settings,
    IAutomationFactory automationFactory
) : AppBase<NoAppSettings>(settings)
{
    protected override IEnumerable<IAutomation> CreateAutomations()
    {
        var danielController = personControllerFactory.Create(entities.Daniel);
        var athenaController = personControllerFactory.Create(entities.Athena);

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
