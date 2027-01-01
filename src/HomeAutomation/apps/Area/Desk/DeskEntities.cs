using HomeAutomation.apps.Area.LivingRoom;

namespace HomeAutomation.apps.Area.Desk;

public class DeskEntities(Entities entities, LivingRoomEntities livingRoom)
{
    public MotionLight Light =>
        new(
            MasterSwitch: entities.Switch.LgTvMotionSensor,
            Presence: entities.BinarySensor.DeskMotionSensorOccupancy,
            SensorDelay: entities.Number.DeskMotionSensorClearDelay,
            Light: entities.Light.LgDisplay
        );

    /// <summary>
    /// The LG TV used as the monitor. Its helpers in Home Assistant wake it, wait for it before they pick an input and
    /// set its brightness, so the automations here only say when.
    /// </summary>
    public MediaPlayerEntity Display => entities.MediaPlayer.DeskLgTv;

    /// <summary>The webOS integration behind <see cref="Display"/>, for commands only it takes.</summary>
    public MediaPlayerEntity DisplayRemote => entities.MediaPlayer.DeskLgTvWebos;
    public SwitchEntity DesktopPower => entities.Switch.DanielPc;

    public LightEntity SalaLights => livingRoom.SalaLights;
}
