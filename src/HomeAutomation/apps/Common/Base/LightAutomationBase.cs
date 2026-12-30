namespace HomeAutomation.apps.Common.Base;

public abstract class LightAutomationBase(MotionLight light, ILogger logger)
    : ToggleableAutomation(light.MasterSwitch, logger)
{
    protected readonly BinarySensorEntity MotionSensor = light.Presence;
    protected readonly NumberEntity? SensorDelay = light.Sensor.SensorDelay;
    protected readonly LightEntity Light = light.Light;
    protected virtual int SensorWaitTime => 15;
    protected virtual int SensorActiveDelayValue => 5;
    protected virtual int SensorInactiveDelayValue => 1;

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
        if (SensorDelay == null)
        {
            Logger.LogDebug(
                "No sensor delay entity configured for {AutomationType}",
                GetType().Name
            );
            yield break;
        }

        Logger.LogDebug(
            "Configuring sensor delay automations: ActiveValue={ActiveValue}, InactiveValue={InactiveValue}, WaitTime={WaitTime}s",
            SensorActiveDelayValue,
            SensorInactiveDelayValue,
            SensorWaitTime
        );

        yield return MotionSensor
            .OnOccupied(new(Seconds: SensorWaitTime))
            .Subscribe(_ =>
            {
                Logger.LogDebug(
                    "Motion sustained for {WaitTime}s - setting sensor delay to active value {Value}",
                    SensorWaitTime,
                    SensorActiveDelayValue
                );
                SensorDelay.SetNumericValue(SensorActiveDelayValue);
            });
        yield return MotionSensor
            .OnCleared(new(Seconds: SensorWaitTime))
            .Subscribe(_ =>
            {
                Logger.LogDebug(
                    "Motion cleared for {WaitTime}s - setting sensor delay to inactive value {Value}",
                    SensorWaitTime,
                    SensorInactiveDelayValue
                );
                SensorDelay.SetNumericValue(SensorInactiveDelayValue);
            });
        yield return MotionSensor
            .OnFlickering()
            .Subscribe(events =>
            {
                Logger.LogDebug(
                    "Motion sensor flickering detected ({EventCount} events) - setting sensor delay to active value {Value}",
                    events,
                    SensorActiveDelayValue
                );
                SensorDelay.SetNumericValue(SensorActiveDelayValue);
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
