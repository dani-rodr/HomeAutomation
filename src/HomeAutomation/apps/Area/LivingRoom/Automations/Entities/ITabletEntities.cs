namespace HomeAutomation.apps.Area.LivingRoom.Automations.Entities;

public interface ITabletEntities : ILightAutomationEntities
{
    BinarySensorEntity TabletActive { get; }
    LightEntity RoomLights { get; }
    NumericSensorEntity BatteryLevel { get; }
    SwitchEntity Charger { get; }
}
