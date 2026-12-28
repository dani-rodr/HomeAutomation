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

    public MediaPlayerEntity Display => entities.MediaPlayer.LgWebosSmartTv;
    public SwitchEntity DesktopPower => entities.Switch.DanielPc;
    public InputButtonEntity RemotePcButton => entities.InputButton.RemotePc;

    public LightEntity SalaLights => livingRoom.SalaLights;
}
