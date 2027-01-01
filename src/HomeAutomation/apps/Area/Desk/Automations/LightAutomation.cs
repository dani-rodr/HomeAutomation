using HomeAutomation.apps.Area.Desk.Config;

namespace HomeAutomation.apps.Area.Desk.Automations;

public class LightAutomation(
    DeskEntities entities,
    DeskLightSettings settings,
    ILogger<LightAutomation> logger
) : LightAutomationBase(entities.Light, sensorSettings: null, logger)
{
    // The screen also goes on and off with the TV itself
    private static readonly TimeSpan TvPowerChange = TimeSpan.FromSeconds(2);
    private DeskLightSettings Settings => settings;

    protected override bool IsChangedByHand(StateChange change) =>
        !(
            change.New?.LastChanged - entities.Display.EntityState?.LastChanged is { } sinceTv
            && sinceTv.Duration() < TvPowerChange
        );

    /// <summary>
    /// Turning the screen on or off by hand pauses the motion automation only until the TV turns off.
    /// </summary>
    protected override IEnumerable<IDisposable> GetAdditionalPersistentAutomations() =>
        [
            entities
                .Display.OnTurnedOff(new(StartImmediately: false, AllowFromUnavailable: false))
                .Where(_ => MasterSwitch.IsOff())
                .Subscribe(_ => MasterSwitch.TurnOn()),
        ];

    protected override void ControlLightOnMotionChange(StateChange evt)
    {
        // Turning on the light would also turn on the TV
        if (entities.Display.IsOff())
        {
            return;
        }

        base.ControlLightOnMotionChange(evt);
    }

    protected override IEnumerable<IDisposable> GetLightAutomations() =>
        [GetLightMotionAutomation(), GetSalaLightsAutomation()];

    protected override IEnumerable<IDisposable> GetSensorDelayAutomations()
    {
        yield return entities
            .Display.StateAllChangesWithCurrent()
            .Select(e => e.New?.Attributes?.Source)
            .DistinctUntilChanged()
            .Subscribe(source =>
            {
                var delay =
                    source == DisplayAutomation.PcSource
                        ? Settings.LongSensorDelaySeconds
                        : Settings.ShortSensorDelaySeconds;

                SensorDelay?.SetNumericValue(delay);
            });
    }

    private IDisposable GetLightMotionAutomation() =>
        MotionSensor
            .OnChanges()
            .Subscribe(e =>
            {
                if (entities.Display.IsOff())
                {
                    return;
                }

                if (e.IsOn())
                {
                    Light.TurnOn();
                }
                else if (e.IsOff())
                {
                    Light.TurnOff();
                }
            });

    private IDisposable GetSalaLightsAutomation() =>
        entities
            .SalaLights.OnChanges()
            .Where(_ => Light.IsOn())
            .Delay(TimeSpan.FromMilliseconds(1), SchedulerProvider.Current)
            .Subscribe(state =>
            {
                var brightness = state.IsOn()
                    ? Settings.BrightnessWhenSalaOn
                    : Settings.BrightnessWhenSalaOff;

                Logger.LogDebug(
                    "Updating Montior Brightness to {Brightness}. based on Sala Lights.",
                    brightness
                );

                Light.TurnOn(brightness: brightness);
            });
}
