using HomeAutomation.apps.Area.Bathroom;
using HomeAutomation.apps.Area.Pantry.Devices;

namespace HomeAutomation.apps.Area.Pantry;

public class PantryEntities(Entities entities, MotionSensor motionSensor, BathroomEntities bathroom)
{
    public MotionSensor MotionSensor => motionSensor;

    public MotionLight Light =>
        new(
            MasterSwitch: entities.Switch.PantryMotionSensor,
            Presence: entities.BinarySensor.PantryMotionSensors,
            Sensor: motionSensor,
            Light: entities.Light.PantryLights
        );

    public LightEntity MirrorLight => entities.Light.ControllerRgbDf1c0d;
    public BinarySensorEntity MiScalePresenceSensor =>
        entities.BinarySensor.BedroomMotionSensorMiScalePresence;

    public MotionLight Bathroom => bathroom.Light;
}
