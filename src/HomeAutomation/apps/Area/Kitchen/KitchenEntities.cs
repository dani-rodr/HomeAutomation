namespace HomeAutomation.apps.Area.Kitchen;

public class KitchenEntities(Entities entities)
{
    public MotionLight Light =>
        new(
            MasterSwitch: entities.Switch.KitchenMotionSensor,
            Presence: entities.BinarySensor.KitchenMotionSensors,
            SensorDelay: entities.Number.KitchenMotionSensorClearDelay,
            Light: entities.Light.KitchenLightStrip
        );

    public BinarySensorEntity PowerPlug =>
        entities.BinarySensor.KitchenInductionCookerPlugPowerExceedsThreshold;

    public SwitchEntity CookingAutomation => entities.Switch.CookingAutomation;
    public NumericSensorEntity InductionPower => entities.Sensor.KitchenInductionCookerPlugPower;
    public ButtonEntity InductionTurnOff => entities.Button.InductionCookerPower;
    public SensorEntity AirFryerStatus => entities.Sensor.LivingRoomAirFryerOperatingStatus;
}
