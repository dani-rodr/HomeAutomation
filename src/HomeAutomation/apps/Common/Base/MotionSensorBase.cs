using System.Linq;

namespace HomeAutomation.apps.Common.Base;

/// <summary>
/// An LD2410 motion sensor running the shared ESPHome firmware (esphome/Common/ld2410.base.yaml in
/// dani-rodr/HomeAssistant-Configuration). The sensor decides presence, recovers and restarts on its
/// own. This class only exposes its delay and, in engineering mode, logs which gate saw movement.
/// </summary>
public abstract class MotionSensorBase(
    ITypedEntityFactory factory,
    string deviceName,
    ILogger logger
) : ToggleableAutomation(factory.Create<SwitchEntity>(deviceName, "engineering_mode"), logger)
{
    private readonly BinarySensorEntity SmartPresence = factory.Create<BinarySensorEntity>(
        deviceName,
        "smart_presence"
    );
    public NumberEntity SensorDelay { get; } =
        factory.Create<NumberEntity>(deviceName, "still_target_delay");
    private readonly IReadOnlyList<Ld2410ZoneData> Zones =
    [
        .. InitializeZoneEntities(deviceName, factory),
    ];

    protected override IEnumerable<IDisposable> GetPersistentAutomations() => [];

    protected override IEnumerable<IDisposable> GetToggleableAutomations() =>
        [
            SmartPresence
                .OnOccupied(new(StartImmediately: false, AllowFromUnavailable: false))
                .Subscribe(_ => MotionCalibrator.LogMotionTrigger(Zones, Logger)),
        ];

    private static IEnumerable<Ld2410ZoneData> InitializeZoneEntities(
        string deviceName,
        ITypedEntityFactory factory
    ) =>
        Enumerable
            .Range(0, 9)
            .Select(i => new Ld2410ZoneData(
                factory.Create<NumberEntity>(deviceName, $"g{i}_move_threshold"),
                factory.Create<NumberEntity>(deviceName, $"g{i}_still_threshold"),
                factory.Create<NumericSensorEntity>(deviceName, $"g{i}_move_energy"),
                factory.Create<NumericSensorEntity>(deviceName, $"g{i}_still_energy")
            ));
}

public static class MotionCalibrator
{
    public static void LogMotionTrigger(IReadOnlyList<Ld2410ZoneData> zones, ILogger logger)
    {
        foreach (var zone in zones)
        {
            if (zone.MoveEnergy.State <= zone.MoveThreshold.State)
            {
                continue;
            }
            logger.LogInformation(
                "{MoveEnergyId}: MoveEnergy={MoveEnergy}, {MoveThresholdId}: MoveThreshold={MoveThreshold}",
                zone.MoveEnergy.EntityId,
                zone.MoveEnergy.State,
                zone.MoveThreshold.EntityId,
                zone.MoveThreshold.State
            );
        }
    }
}

public record Ld2410ZoneData(
    NumberEntity MoveThreshold,
    NumberEntity StillThreshold,
    NumericSensorEntity MoveEnergy,
    NumericSensorEntity StillEnergy
);
