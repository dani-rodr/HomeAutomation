using HomeAutomation.apps.Area.Bedroom.Devices;
using HomeAutomation.apps.Common;

namespace HomeAutomation.apps.Area.Bedroom;

public class BedroomEntities(Entities entities, MotionSensor motionSensor, GlobalEntities global)
{
    public MotionSensor MotionSensor => motionSensor;
    public BinarySensorEntity Presence => entities.BinarySensor.BedroomPresenceSensors;
    public BinarySensorEntity Door => entities.BinarySensor.ContactSensorDoor;

    public MotionLight Light =>
        new(
            MasterSwitch: entities.Switch.BedroomMotionSensor,
            Presence: Presence,
            Sensor: motionSensor,
            Light: entities.Light.BedLights
        );

    public SwitchEntity MainFan => entities.Switch.Sonoff100238104e1;
    public MotionFan Fan =>
        new(
            MasterSwitch: entities.Switch.BedroomFanAutomation,
            Presence: Presence,
            Fans: [MainFan]
        );

    public SwitchEntity ClimateAutomation => entities.Switch.AcAutomation;
    public ClimateEntity AirConditioner => entities.Climate.Ac;
    public ButtonEntity AcFanModeToggle => entities.Button.AcFanModeToggle;
    public InputBooleanEntity PowerSavingMode => entities.InputBoolean.AcPowerSavingMode;

    public BinarySensorEntity House => global.House;
    public WeatherEntity Weather => global.Weather;
}
