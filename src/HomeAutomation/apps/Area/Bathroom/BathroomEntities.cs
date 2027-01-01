namespace HomeAutomation.apps.Area.Bathroom;

public class BathroomEntities(Entities entities)
{
    public MotionLight Light =>
        new(
            MasterSwitch: entities.Switch.BathroomMotionSensor,
            Presence: entities.BinarySensor.BathroomPresenceSensors,
            SensorDelay: entities.Number.BathroomMotionSensorClearDelay,
            Light: entities.Light.BathroomLights
        );
}
