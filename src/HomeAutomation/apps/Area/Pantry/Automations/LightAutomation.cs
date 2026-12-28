using System.Linq;
using HomeAutomation.apps.Area.Pantry.Automations.Entities;
using HomeAutomation.apps.Area.Pantry.Config;
using NetDaemon.Extensions.Scheduler;

namespace HomeAutomation.apps.Area.Pantry.Automations;

public class LightAutomation(
    IPantryLightEntities entities,
    PantryLightSettings settings,
    ILogger<LightAutomation> logger
) : LightAutomationBase(entities, logger)
{
    private readonly PantryLightSettings _settings = settings;

    protected override int SensorWaitTime => _settings.SensorWaitSeconds;

    protected override int SensorActiveDelayValue => _settings.SensorActiveDelayValue;

    protected override IEnumerable<IDisposable> GetAdditionalPersistentAutomations() =>
        [.. AutoToggleBathroomMotionSensor(), .. TurnOnMasterSwitchDaily()];

    protected override IEnumerable<IDisposable> GetLightAutomations() =>
        [
            MotionSensor.OnOccupied().Subscribe(_ => Light.TurnOn()),
            MotionSensor
                .OnCleared()
                .Subscribe(_ =>
                {
                    Light.TurnOff();
                }),
            .. GetMirrorLightAutomations(),
        ];

    private IEnumerable<IDisposable> GetMirrorLightAutomations() =>
        [
            entities
                .MiScalePresenceSensor.OnOccupied()
                .Where(_ => MotionSensor.IsOccupied())
                .Subscribe(_ => entities.MirrorLight.TurnOn()),
            MotionSensor
                .OnCleared()
                .Subscribe(_ =>
                {
                    entities.MirrorLight.TurnOff();
                }),
        ];

    private IEnumerable<IDisposable> TurnOnMasterSwitchDaily()
    {
        if (!TimeOnly.TryParse(_settings.MasterSwitchTurnOnTime, out var time))
        {
            yield break;
        }

        yield return SchedulerProvider.Current.ScheduleCron(
            $"{time.Minute} {time.Hour} * * *",
            () =>
            {
                Logger.LogDebug("Daily turn-on time {Time} - enabling master switch", time);
                MasterSwitch.TurnOn();
            }
        );
    }

    private IEnumerable<IDisposable> AutoToggleBathroomMotionSensor()
    {
        yield return MotionSensor
            .OnOccupied()
            .Subscribe(_ =>
            {
                Logger.LogDebug(
                    "Pantry motion detected - activating bathroom automation {EntityId}",
                    entities.BathroomMotionAutomation.EntityId
                );

                entities.BathroomMotionAutomation.TurnOn();
            });

        yield return DeactivateWhenBothSensorsClear(MotionSensor, entities.BathroomMotionSensor);

        yield return DeactivateWhenBothSensorsClear(entities.BathroomMotionSensor, MotionSensor);
    }

    IDisposable DeactivateWhenBothSensorsClear(
        BinarySensorEntity triggerSensor,
        BinarySensorEntity otherSensor,
        int? turnOffDelay = null
    ) =>
        triggerSensor
            .OnCleared(
                new(Seconds: turnOffDelay ?? _settings.BathroomAutomationTurnOffDelaySeconds)
            )
            .Where(_ => otherSensor.IsClear())
            .Subscribe(_ =>
            {
                Logger.LogDebug(
                    "{Trigger} remained off for {turnOffDelay} seconds and {Other} is also off - deactivating bathroom automation {EntityId}",
                    triggerSensor.EntityId,
                    turnOffDelay ?? _settings.BathroomAutomationTurnOffDelaySeconds,
                    otherSensor.EntityId,
                    entities.BathroomMotionAutomation.EntityId
                );

                entities.BathroomMotionAutomation.TurnOff();
            });
}
