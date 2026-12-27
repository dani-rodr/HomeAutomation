using HomeAutomation.apps.Area.LivingRoom.Devices;

namespace HomeAutomation.apps.Area.LivingRoom.Automations.Entities;

public class FanEntities(LivingRoomFanDevices devices) : ILivingRoomFanEntities
{
    public SwitchEntity MasterSwitch => devices.FanAutomation;
    public BinarySensorEntity MotionSensor => devices.SecondaryMotionSensor;
    public IEnumerable<SwitchEntity> Fans => [devices.CeilingFan, devices.StandFan];
}
