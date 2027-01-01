using HomeAutomation.apps.Area.LivingRoom.Automations;
using HomeAutomation.apps.Area.LivingRoom.Config;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Area.LivingRoom;

public class LivingRoomApp(
    LivingRoomEntities entities,
    ILiveAppConfig<LivingRoomSettings> settings,
    IDimmingLightControllerFactory dimmingLightControllerFactory,
    IAutomationFactory automationFactory
) : AppBase<LivingRoomSettings>(settings)
{
    protected override IEnumerable<IAutomation> CreateAutomations()
    {
        yield return automationFactory.Create<FanAutomation>(entities, Settings.Fan);

        yield return automationFactory.Create<AirQualityAutomation>(entities, Settings.AirQuality);

        yield return automationFactory.Create<TabletAutomation>(entities);

        yield return automationFactory.Create<TvAutomation>(entities, Settings.Tv);

        yield return automationFactory.Create<LightAutomation>(
            entities,
            Settings.Light,
            dimmingLightControllerFactory.Create(entities.Light.SensorDelay)
        );
    }
}
