namespace HomeAutomation.apps.Common;

/// <summary>Entities that belong to the whole house and are used by more than one area.</summary>
public class GlobalEntities(Entities entities)
{
    public BinarySensorEntity House => entities.BinarySensor.House;
    public WeatherEntity Weather => entities.Weather.Home;
}
