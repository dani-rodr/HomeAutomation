namespace HomeAutomation.apps.Common.Security.People;

public interface IPersonEntities
{
    string Name { get; }
    InputBooleanEntity Presence { get; }
    ButtonEntity ToggleLocation { get; }
    CounterEntity Counter { get; }
    IEnumerable<BinarySensorEntity> HomeTriggers { get; }
    IEnumerable<BinarySensorEntity> AwayTriggers { get; }
    IEnumerable<BinarySensorEntity> DirectUnlockTriggers { get; }

    /// <summary>
    /// When false, home triggers only mark the person as home and never unlock the door.
    /// </summary>
    bool UnlockOnHomeTrigger { get; }
}
