using HomeAutomation.apps.Area.Kitchen;
using HomeAutomation.apps.Area.LivingRoom.Devices;
using HomeAutomation.apps.Area.Pantry;
using HomeAutomation.apps.Common;

namespace HomeAutomation.apps.Area.LivingRoom;

public class LivingRoomEntities(
    Entities entities,
    MotionSensor motionSensor,
    KitchenEntities kitchen,
    PantryEntities pantry,
    GlobalEntities global
)
{
    public MotionSensor MotionSensor => motionSensor;
    public BinarySensorEntity Presence => entities.BinarySensor.LivingRoomPresenceSensors;

    public MotionLight Light =>
        new(
            MasterSwitch: entities.Switch.SalaMotionSensor,
            Presence: Presence,
            Sensor: motionSensor,
            Light: entities.Light.SalaLightsGroup
        );
    public LightEntity SalaLights => entities.Light.SalaLights;

    public SwitchEntity StandFan => entities.Switch.Sonoff10023810231;
    public MotionFan Fan =>
        new(
            MasterSwitch: entities.Switch.SalaFanAutomation,
            Presence: entities.BinarySensor.SalaMotionSensorSmartPresence,
            Fans: [entities.Switch.CeilingFan, StandFan]
        );

    public MotionFan AirPurifier =>
        new(
            MasterSwitch: entities.Switch.CleanAir,
            Presence: Presence,
            Fans: [entities.Switch.XiaomiSmartAirPurifier4CompactAirPurifierFanSwitch, StandFan]
        );
    public SwitchEntity AirPurifierLed =>
        entities.Switch.XiaomiSmartAirPurifier4CompactAirPurifierLedStatus;
    public NumericSensorEntity Pm25Sensor => entities.Sensor.XiaomiSg753990712Cpa4Pm25DensityP34;

    public MediaPlayerEntity Tv => entities.MediaPlayer.Tcl65c755;
    public NumericSensorEntity TabletBatteryLevel => entities.Sensor.Mipad5BatteryLevel;
    public SwitchEntity TabletCharger => entities.Switch.MipadChargerSocket1;

    public MotionLight Kitchen => kitchen.Light;
    public MotionLight Pantry => pantry.Light;
    public BinarySensorEntity FrontDoor => global.FrontDoor;
}
