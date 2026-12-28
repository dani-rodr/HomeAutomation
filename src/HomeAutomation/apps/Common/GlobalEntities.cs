namespace HomeAutomation.apps.Common;

/// <summary>Entities that belong to the whole house and are used by more than one area.</summary>
public class GlobalEntities(Entities entities)
{
    public BinarySensorEntity House => entities.BinarySensor.House;
    public BinarySensorEntity FrontDoor => entities.BinarySensor.DoorWrapper;
    public WeatherEntity Weather => entities.Weather.Home;
}
