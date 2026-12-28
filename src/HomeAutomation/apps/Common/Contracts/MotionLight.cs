namespace HomeAutomation.apps.Common.Contracts;

/// <summary>A light controlled by motion, with the master switch that enables its automation.</summary>
/// <param name="Presence">
/// What the light follows. It can combine several sensors, so it is separate from <paramref name="Sensor"/>.
/// </param>
public record MotionLight(
    SwitchEntity MasterSwitch,
    BinarySensorEntity Presence,
    MotionSensorBase Sensor,
    LightEntity Light
) : ILightAutomationEntities
{
    // Lets LightAutomationBase accept this record while other rooms still use interfaces.
    BinarySensorEntity IMotionBase.MotionSensor => Presence;
    NumberEntity ILightAutomationEntities.SensorDelay => Sensor.SensorDelay;
    ButtonEntity ILightAutomationEntities.Restart => Sensor.Restart;
}
