using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Common.Base;

/// <param name="light">The light and the sensors it follows.</param>
/// <param name="sensorSettings">
/// The room's sensor delays. Null only when the room overrides <see cref="GetSensorDelayAutomations"/>.
/// </param>
/// <param name="logger">The automation's logger.</param>
public abstract class LightAutomationBase(
    MotionLight light,
    MotionLightSettings? sensorSettings,
    ILogger logger
) : ToggleableAutomation(light.MasterSwitch, logger)
{
    protected readonly BinarySensorEntity MotionSensor = light.Presence;
    protected readonly NumberEntity? SensorDelay = light.Sensor.SensorDelay;
    protected readonly LightEntity Light = light.Light;

    /// <summary>
    /// When true, manually turning the light off always disables the automation, even when unoccupied.
    /// </summary>
    protected virtual bool DisableOnManualOff => false;

    /// <summary>
    /// When true, manually turning the light on always disables the automation, even when occupied.
    /// </summary>
    protected virtual bool DisableOnManualOn => false;

    /// <summary>
    /// Override when the light can also change on its own. Such a change must not enable or disable the automation.
    /// </summary>
    protected virtual bool IsChangedByHand(StateChange change) => true;

    protected override IEnumerable<IDisposable> GetPersistentAutomations() =>
        [
            Light
                .OnChanges(
                    new(
                        StartImmediately: false,
                        AllowFromUnavailable: false,
                        Condition: s => s.IsAvailable()
                    )
                )
                .IsManuallyOperated()
                .Where(IsChangedByHand)
                .Subscribe(ControlMasterSwitchOnLightChange),
            MasterSwitch
                .OnTurnedOn(new(StartImmediately: false))
                .Subscribe(ControlLightOnMotionChange),
            .. GetAdditionalPersistentAutomations(),
        ];

    protected override IEnumerable<IDisposable> GetToggleableAutomations() =>
        [
            .. GetLightAutomations(),
            .. GetSensorDelayAutomations(),
            .. GetAdditionalSwitchableAutomations(),
        ];

    protected virtual IEnumerable<IDisposable> GetLightAutomations() => [];

    protected virtual IEnumerable<IDisposable> GetAdditionalSwitchableAutomations() => [];

    protected virtual IEnumerable<IDisposable> GetAdditionalPersistentAutomations() => [];

    protected virtual IEnumerable<IDisposable> GetSensorDelayAutomations()
    {
        if (SensorDelay == null || sensorSettings == null)
        {
            Logger.LogDebug("No sensor delay configured for {AutomationType}", GetType().Name);
            yield break;
        }

        Logger.LogDebug(
            "Configuring sensor delay automations: ActiveValue={ActiveValue}, InactiveValue={InactiveValue}, WaitTime={WaitTime}s",
            sensorSettings.SensorActiveDelayValue,
            sensorSettings.SensorInactiveDelayValue,
            sensorSettings.SensorWaitSeconds
        );

        yield return MotionSensor
            .OnOccupied(new(Seconds: sensorSettings.SensorWaitSeconds))
            .Subscribe(_ =>
            {
                Logger.LogDebug(
                    "Motion sustained for {WaitTime}s - setting sensor delay to active value {Value}",
                    sensorSettings.SensorWaitSeconds,
                    sensorSettings.SensorActiveDelayValue
                );
                SensorDelay.SetNumericValue(sensorSettings.SensorActiveDelayValue);
            });
        yield return MotionSensor
            .OnCleared(new(Seconds: sensorSettings.SensorWaitSeconds))
            .Subscribe(_ =>
            {
                Logger.LogDebug(
                    "Motion cleared for {WaitTime}s - setting sensor delay to inactive value {Value}",
                    sensorSettings.SensorWaitSeconds,
                    sensorSettings.SensorInactiveDelayValue
                );
                SensorDelay.SetNumericValue(sensorSettings.SensorInactiveDelayValue);
            });
        yield return MotionSensor
            .OnFlickering()
            .Subscribe(events =>
            {
                Logger.LogDebug(
                    "Motion sensor flickering detected ({EventCount} events) - setting sensor delay to active value {Value}",
                    events,
                    sensorSettings.SensorActiveDelayValue
                );
                SensorDelay.SetNumericValue(sensorSettings.SensorActiveDelayValue);
            });
    }

    private void ControlMasterSwitchOnLightChange(StateChange evt)
    {
        var lightState = Light.IsOn();
        var motionState = MotionSensor.IsOccupied();

        Logger.LogDebug(
            "LightChange detected: Light.IsOn={Light}, MotionSensor.IsOccupied={Motion}",
            lightState,
            motionState
        );

        var alwaysDisable = lightState ? DisableOnManualOn : DisableOnManualOff;

        if (lightState == motionState && !alwaysDisable)
        {
            Logger.LogDebug("Enabling automation via MasterSwitch (states match)");
            MasterSwitch.TurnOn();
            return;
        }

        Logger.LogDebug("Disabling automation via MasterSwitch");
        MasterSwitch.TurnOff();
    }

    protected virtual void ControlLightOnMotionChange(StateChange evt)
    {
        Logger.LogDebug(
            "Motion state changed: {OldState} → {NewState} for {EntityId} by {UserId}",
            evt.Old?.State,
            evt.New?.State,
            MotionSensor.EntityId,
            evt.Username() ?? "unknown"
        );

        if (MotionSensor.IsOn())
        {
            Logger.LogDebug("Motion detected - turning on light {EntityId}", Light.EntityId);
            Light.TurnOn();
            return;
        }

        Logger.LogDebug("Motion cleared - turning off light {EntityId}", Light.EntityId);
        Light.TurnOff();
    }
}
