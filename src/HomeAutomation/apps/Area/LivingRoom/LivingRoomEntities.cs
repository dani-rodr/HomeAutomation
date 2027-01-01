using HomeAutomation.apps.Area.Kitchen;
using HomeAutomation.apps.Area.Pantry;

namespace HomeAutomation.apps.Area.LivingRoom;

public class LivingRoomEntities(Entities entities, KitchenEntities kitchen, PantryEntities pantry)
{
    public BinarySensorEntity Presence => entities.BinarySensor.LivingRoomPresenceSensors;
    public BinarySensorEntity FrontDoor => entities.BinarySensor.DoorWrapper;

    public MotionLight Light =>
        new(
            MasterSwitch: entities.Switch.SalaMotionSensor,
            Presence: Presence,
            SensorDelay: entities.Number.SalaMotionSensorClearDelay,
            Light: entities.Light.SalaLightsGroup
        );
    public LightEntity SalaLights => entities.Light.SalaLights;

    public SwitchEntity StandFan => entities.Switch.Sonoff10023810231;
    public MotionFan Fan =>
        new(
            MasterSwitch: entities.Switch.SalaFanAutomation,
            Presence: entities.BinarySensor.SalaMotionSensorOccupancy,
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
    public MediaPlayerEntity TvAdb => entities.MediaPlayer.Adb65c755;
    public LightEntity TvDisplay => entities.Light.TclDisplay;
    public LightEntity TvBacklight => entities.Light.TvBacklight3Lite;
    public SwitchEntity TvAutomation => entities.Switch.TvAutomation;

    public NumericSensorEntity TabletBatteryLevel => entities.Sensor.Mipad5BatteryLevel;
    public SwitchEntity TabletCharger => entities.Switch.MipadChargerSocket1;

    public MotionLight Kitchen => kitchen.Light;
    public MotionLight Pantry => pantry.Light;
}
