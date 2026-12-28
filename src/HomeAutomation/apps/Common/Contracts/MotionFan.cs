namespace HomeAutomation.apps.Common.Contracts;

/// <summary>Fans controlled by motion, with the master switch that enables their automation.</summary>
/// <param name="Fans">The first fan is the main one.</param>
public record MotionFan(
    SwitchEntity MasterSwitch,
    BinarySensorEntity Presence,
    IReadOnlyList<SwitchEntity> Fans
);
