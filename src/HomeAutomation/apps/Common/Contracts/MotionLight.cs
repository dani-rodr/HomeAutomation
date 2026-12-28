namespace HomeAutomation.apps.Common.Contracts;

/// <summary>A room's presence sensor with the delay and restart entities that belong to it.</summary>
public record MotionSensorDevice(
    BinarySensorEntity Presence,
    NumberEntity Delay,
    ButtonEntity Restart
);

/// <summary>A light controlled by motion, with the master switch that enables its automation.</summary>
public record MotionLight(SwitchEntity MasterSwitch, MotionSensorDevice Sensor, LightEntity Light)
    : ILightAutomationEntities
{
    // Lets LightAutomationBase accept this record while other rooms still use interfaces.
    BinarySensorEntity IMotionBase.MotionSensor => Sensor.Presence;
    NumberEntity ILightAutomationEntities.SensorDelay => Sensor.Delay;
    ButtonEntity ILightAutomationEntities.Restart => Sensor.Restart;
}
