using HomeAutomation.apps.Area.Bathroom;

namespace HomeAutomation.apps.Area.Pantry;

public class PantryEntities(Entities entities, BathroomEntities bathroom)
{
    public MotionLight Light =>
        new(
            MasterSwitch: entities.Switch.PantryMotionSensor,
            Presence: entities.BinarySensor.PantryMotionSensors,
            SensorDelay: entities.Number.PantryMotionSensorClearDelay,
            Light: entities.Light.PantryLights
        );

    public LightEntity MirrorLight => entities.Light.ControllerRgbDf1c0d;
    public BinarySensorEntity MiScalePresenceSensor =>
        entities.BinarySensor.BedroomMotionSensorMiScalePresence;

    public MotionLight Bathroom => bathroom.Light;
}
