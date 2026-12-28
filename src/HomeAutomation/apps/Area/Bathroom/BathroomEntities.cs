using HomeAutomation.apps.Area.Bathroom.Devices;

namespace HomeAutomation.apps.Area.Bathroom;

public class BathroomEntities(Entities entities, MotionSensor motionSensor)
{
    public MotionSensor MotionSensor => motionSensor;

    public MotionLight Light =>
        new(
            MasterSwitch: entities.Switch.BathroomMotionSensor,
            Presence: entities.BinarySensor.BathroomPresenceSensors,
            Sensor: motionSensor,
            Light: entities.Light.BathroomLights
        );
}
