using HomeAutomation.apps.Area.Desk.Devices;
using HomeAutomation.apps.Area.LivingRoom;

namespace HomeAutomation.apps.Area.Desk;

public class DeskEntities(
    Entities entities,
    MotionSensor motionSensor,
    LivingRoomEntities livingRoom
)
{
    public MotionSensor MotionSensor => motionSensor;

    public MotionLight Light =>
        new(
            MasterSwitch: entities.Switch.LgTvMotionSensor,
            Presence: entities.BinarySensor.DeskMotionSensorSmartPresence,
            Sensor: motionSensor,
            Light: entities.Light.LgDisplay
        );

    /// <summary>
    /// The LG TV used as the monitor. Its helpers in Home Assistant wake it, wait for it before they pick an input and
    /// set its brightness, so the automations here only say when.
    /// </summary>
    public MediaPlayerEntity Display => entities.MediaPlayer.LgTv;
    public SwitchEntity DesktopPower => entities.Switch.DanielPc;
    public InputButtonEntity RemotePcButton => entities.InputButton.RemotePc;

    public LightEntity SalaLights => livingRoom.SalaLights;
}
