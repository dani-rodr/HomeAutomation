using System.Linq;
using HomeAutomation.apps.Area.Bedroom.Config;

namespace HomeAutomation.apps.Area.Bedroom.Automations;

public class LightAutomation(
    BedroomEntities entities,
    BedroomLightSettings settings,
    ILogger<LightAutomation> logger
) : LightAutomationBase(entities.Light, settings, logger)
{
    private readonly SwitchEntity _leftSideFanSwitch = entities.MainFan;
    private readonly BedroomLightSettings _settings = settings;

    protected override bool DisableOnManualOff => true;

    protected override IEnumerable<IDisposable> GetAdditionalPersistentAutomations() =>
        [.. GetLightSwitchAutomations(), .. base.GetSensorDelayAutomations()];

    /// <summary>
    /// Empty because the delays are persistent here: they also apply while the light automation is off.
    /// </summary>
    protected override IEnumerable<IDisposable> GetSensorDelayAutomations() => [];

    protected override IEnumerable<IDisposable> GetLightAutomations() =>
        [
            MotionSensor.OnOccupied().Subscribe(_ => Light.TurnOn()),
            MotionSensor.OnCleared().Subscribe(_ => Light.TurnOff()),
        ];

    private IEnumerable<IDisposable> GetLightSwitchAutomations()
    {
        yield return _leftSideFanSwitch
            .OnDoubleClick(timeout: _settings.LightSwitchDoubleClickTimeoutSeconds)
            .Subscribe(e =>
            {
                ToggleLightsViaSwitch(e.First());
            });

        yield return Light
            .OnTurnedOn(new(StartImmediately: false))
            .IsSystemOperated()
            .Subscribe(_ => MasterSwitch.TurnOn());
    }

    private void ToggleLightsViaSwitch(StateChange e)
    {
        if (!HaIdentity.IsPhysicallyOperated(e.UserId()))
        {
            return;
        }

        Light.Toggle();

        MasterSwitch.TurnOff();
    }
}
