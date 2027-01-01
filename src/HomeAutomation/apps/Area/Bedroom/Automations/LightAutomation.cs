using HomeAutomation.apps.Area.Bedroom.Config;

namespace HomeAutomation.apps.Area.Bedroom.Automations;

public class LightAutomation(
    BedroomEntities entities,
    BedroomLightSettings settings,
    ILogger<LightAutomation> logger
) : LightAutomationBase(entities.Light, settings, logger)
{
    protected override bool DisableOnManualOff => true;

    protected override IEnumerable<IDisposable> GetAdditionalPersistentAutomations() =>
        [
            Light
                .OnTurnedOn(new(StartImmediately: false))
                .IsSystemOperated()
                .Subscribe(_ => MasterSwitch.TurnOn()),
            .. base.GetSensorDelayAutomations(),
        ];

    /// <summary>
    /// Empty because the delays are persistent here: they also apply while the light automation is off.
    /// </summary>
    protected override IEnumerable<IDisposable> GetSensorDelayAutomations() => [];

    protected override IEnumerable<IDisposable> GetLightAutomations() =>
        [
            MotionSensor.OnOccupied().Subscribe(_ => Light.TurnOn()),
            MotionSensor.OnCleared().Subscribe(_ => Light.TurnOff()),
        ];
}
