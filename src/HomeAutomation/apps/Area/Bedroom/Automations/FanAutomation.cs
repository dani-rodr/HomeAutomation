using System.Reactive.Disposables;

namespace HomeAutomation.apps.Area.Bedroom.Automations;

public class FanAutomation(BedroomEntities entities, ILogger<FanAutomation> logger)
    : FanAutomationBase(entities.Fan, logger)
{
    protected override IDisposable GetIdleOperationAutomations() => Disposable.Empty;

    protected override IEnumerable<IDisposable> GetPersistentAutomations()
    {
        yield return MainFan
            .OnChanges()
            .IsManuallyOperated()
            .Subscribe(_ =>
            {
                if (MainFan.IsOn() && MotionSensor.IsOn())
                {
                    MasterSwitch.TurnOn();

                    return;
                }

                MasterSwitch.TurnOff();
            });
    }

    protected override IEnumerable<IDisposable> GetToggleableAutomations() =>
        [
            MotionSensor.OnOccupied().Subscribe(e => TurnOnFans(e)),
            MotionSensor.OnCleared().Subscribe(e => TurnOffFans(e)),
        ];
}
