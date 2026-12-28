using HomeAutomation.apps.Area.Bathroom.Devices;

namespace HomeAutomation.apps.Area.Pantry.Devices;

public class PantryDevices(Entities entities, BathroomDevices bathroom)
{
    public MotionLight Light { get; } =
        new(
            MasterSwitch: entities.Switch.PantryMotionSensor,
            Sensor: new(
                Presence: entities.BinarySensor.PantryMotionSensors,
                Delay: entities.Number.PantryMotionSensorStillTargetDelay,
                Restart: entities.Button.PantryMotionSensorRestartEsp32
            ),
            Light: entities.Light.PantryLights
        );

    public LightEntity MirrorLight { get; } = entities.Light.ControllerRgbDf1c0d;
    public BinarySensorEntity MiScalePresenceSensor { get; } =
        entities.BinarySensor.BedroomMotionSensorMiScalePresence;

    public SwitchEntity BathroomMotionAutomation { get; } = bathroom.LightAutomation;
    public BinarySensorEntity BathroomMotionSensor { get; } = bathroom.MotionSensor;
}
