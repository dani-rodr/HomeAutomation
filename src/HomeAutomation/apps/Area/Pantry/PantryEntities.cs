using HomeAutomation.apps.Area.Bathroom.Devices;

namespace HomeAutomation.apps.Area.Pantry;

public class PantryEntities(
    Entities entities,
    Devices.MotionSensor motionSensor,
    BathroomDevices bathroom
)
{
    public Devices.MotionSensor MotionSensor { get; } = motionSensor;

    public MotionLight Light { get; } =
        new(
            MasterSwitch: entities.Switch.PantryMotionSensor,
            Presence: entities.BinarySensor.PantryMotionSensors,
            Sensor: motionSensor,
            Light: entities.Light.PantryLights
        );

    public LightEntity MirrorLight { get; } = entities.Light.ControllerRgbDf1c0d;
    public BinarySensorEntity MiScalePresenceSensor { get; } =
        entities.BinarySensor.BedroomMotionSensorMiScalePresence;

    public SwitchEntity BathroomMotionAutomation { get; } = bathroom.LightAutomation;
    public BinarySensorEntity BathroomMotionSensor { get; } = bathroom.MotionSensor;
}
