namespace HomeAutomation.apps.Common.Contracts;

/// <summary>A light controlled by motion, with the master switch that enables its automation.</summary>
/// <param name="Presence">
/// What the light follows. It can combine several sensors, so it is separate from the room's own sensor.
/// </param>
/// <param name="SensorDelay">
/// How long the room's motion sensor waits before it clears.
/// </param>
public record MotionLight(
    SwitchEntity MasterSwitch,
    BinarySensorEntity Presence,
    NumberEntity SensorDelay,
    LightEntity Light
);
