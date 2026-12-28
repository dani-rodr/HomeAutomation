using HomeAutomation.apps.Area.Kitchen.Devices;

namespace HomeAutomation.apps.Area.Kitchen;

public class KitchenEntities(Entities entities, MotionSensor motionSensor)
{
    public MotionSensor MotionSensor => motionSensor;

    public MotionLight Light =>
        new(
            MasterSwitch: entities.Switch.KitchenMotionSensor,
            Presence: entities.BinarySensor.KitchenMotionSensors,
            Sensor: motionSensor,
            Light: entities.Light.RgbLightStrip
        );

    public BinarySensorEntity PowerPlug => entities.BinarySensor.SmartPlug3PowerExceedsThreshold;

    public SwitchEntity CookingAutomation => entities.Switch.CookingAutomation;
    public NumericSensorEntity InductionPower => entities.Sensor.SmartPlug3SonoffS31Power;
    public ButtonEntity InductionTurnOff => entities.Button.InductionCookerPower;
    public SensorEntity AirFryerStatus =>
        entities.Sensor.XiaomiSmartAirFryerPro4lAirFryerOperatingStatus;
}
