using HomeAutomation.apps.Area.Kitchen;
using HomeAutomation.apps.Area.Pantry;

namespace HomeAutomation.apps.Area.LivingRoom;

public class LivingRoomEntities(Entities entities, KitchenEntities kitchen, PantryEntities pantry)
{
    public BinarySensorEntity Presence => entities.BinarySensor.LivingRoomPresenceSensors;
    public BinarySensorEntity FrontDoor => entities.BinarySensor.DoorWrapper;

    public MotionLight Light =>
        new(
            MasterSwitch: entities.Switch.LivingRoomMotionSensor,
            Presence: Presence,
            SensorDelay: entities.Number.LivingRoomMotionSensorClearDelay,
            Light: entities.Light.LivingRoomLights
        );
    public LightEntity SalaLights => entities.Light.LivingRoomLight1;

    public SwitchEntity StandFan => entities.Switch.LivingRoomStandFan;
    public MotionFan Fan =>
        new(
            MasterSwitch: entities.Switch.LivingRoomFanAutomation,
            Presence: entities.BinarySensor.LivingRoomMotionSensorOccupancy,
            Fans: [entities.Switch.LivingRoomCeilingFan, StandFan]
        );

    public MotionFan AirPurifier =>
        new(
            MasterSwitch: entities.Switch.CleanAir,
            Presence: Presence,
            Fans: [entities.Switch.LivingRoomAirPurifierFanSwitch, StandFan]
        );
    public SwitchEntity AirPurifierLed => entities.Switch.LivingRoomAirPurifierLedStatus;
    public NumericSensorEntity Pm25Sensor => entities.Sensor.LivingRoomAirPurifierPm25Density;

    public MediaPlayerEntity Tv => entities.MediaPlayer.LivingRoomTclTv;
    public MediaPlayerEntity TvAdb => entities.MediaPlayer.LivingRoomTclTvAdb;
    public LightEntity TvDisplay => entities.Light.TclDisplay;
    public LightEntity TvBacklight => entities.Light.LivingRoomTvBacklight;
    public SwitchEntity TvAutomation => entities.Switch.TvAutomation;

    public NumericSensorEntity TabletBatteryLevel => entities.Sensor.Mipad5BatteryLevel;
    public SwitchEntity TabletCharger => entities.Switch.LivingRoomMipadChargerSocket1;

    public MotionLight Kitchen => kitchen.Light;
    public MotionLight Pantry => pantry.Light;
}
