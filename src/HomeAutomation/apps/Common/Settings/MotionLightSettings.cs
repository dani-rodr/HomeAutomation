using System.ComponentModel.DataAnnotations;

namespace HomeAutomation.apps.Common.Settings;

/// <summary>
/// How long a room's motion sensor keeps reporting presence (its still target delay).
/// Shared by every room whose light switches between an active and an inactive delay.
/// </summary>
public abstract class MotionLightSettings
{
    /// <summary>The highest still target delay the motion sensors accept.</summary>
    public const int MaxSensorDelaySeconds = 150;

    [Display(
        Name = "Sensor Wait (s)",
        Description = "Seconds the room must stay occupied or clear before the sensor switches to the active or inactive delay."
    )]
    [Range(0, 300)]
    public int SensorWaitSeconds { get; init; }

    [Display(
        Name = "Sensor Active Delay (s)",
        Description = "Seconds the sensor keeps reporting presence after movement stops, once someone has stayed in the room."
    )]
    [Range(0, MaxSensorDelaySeconds)]
    public int SensorActiveDelayValue { get; init; }

    [Display(
        Name = "Sensor Inactive Delay (s)",
        Description = "Seconds the sensor keeps reporting presence after movement stops, when someone only passes through."
    )]
    [Range(0, MaxSensorDelaySeconds)]
    public int SensorInactiveDelayValue { get; init; }
}
