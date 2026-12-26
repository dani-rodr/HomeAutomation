using System.Linq;
using HomeAutomation.apps.Common.Devices;

namespace HomeAutomation.apps.Security.Automations;

/// <summary>
/// Turns the room automations back on once nothing has moved in the house for a while.
/// </summary>
public class EmptyHouseAutomation(GlobalDevices devices, ILogger<EmptyHouseAutomation> logger)
    : AutomationBase(logger)
{
    private const int EMPTY_DELAY_MINUTES = 5;

    protected override IEnumerable<IDisposable> GetAutomations() =>
        [
            devices
                .OccupancySensors.StateChanges()
                .Throttle(TimeSpan.FromMinutes(EMPTY_DELAY_MINUTES), SchedulerProvider.Current)
                .Where(_ => devices.OccupancySensors.All(sensor => sensor.IsClear()))
                .Subscribe(_ => ResetAutomations()),
        ];

    private void ResetAutomations()
    {
        Logger.LogInformation("House is empty. Turning room automations back on.");

        foreach (var automation in devices.EmptyHouseResetSwitches)
        {
            automation.TurnOn();
        }
    }
}
