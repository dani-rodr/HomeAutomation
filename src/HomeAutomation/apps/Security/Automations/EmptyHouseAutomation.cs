using System.Linq;

namespace HomeAutomation.apps.Security.Automations;

/// <summary>
/// Once nothing has moved in the house for a while, turns the kitchen light and its automation
/// off and the other room automations back on.
/// </summary>
public class EmptyHouseAutomation(SecurityEntities entities, ILogger<EmptyHouseAutomation> logger)
    : AutomationBase(logger)
{
    private const int EMPTY_DELAY_MINUTES = 5;

    protected override IEnumerable<IDisposable> GetAutomations() =>
        [
            entities
                .OccupancySensors.StateChanges()
                .Throttle(TimeSpan.FromMinutes(EMPTY_DELAY_MINUTES), SchedulerProvider.Current)
                .Where(_ => entities.OccupancySensors.All(sensor => sensor.IsClear()))
                .Subscribe(_ => ResetAutomations()),
        ];

    private void ResetAutomations()
    {
        Logger.LogInformation("House is empty. Turning the kitchen off and other automations on.");

        entities.Kitchen.MasterSwitch.TurnOff();
        entities.Kitchen.Light.TurnOff();

        foreach (var automation in entities.EmptyHouseResetSwitches)
        {
            automation.TurnOn();
        }
    }
}
