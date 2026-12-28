namespace HomeAutomation.apps.Common.Contracts;

/// <summary>Someone whose arrivals and departures are tracked.</summary>
public record TrackedPerson
{
    public required string Name { get; init; }
    public required InputBooleanEntity Presence { get; init; }
    public required ButtonEntity ToggleLocation { get; init; }
    public required CounterEntity Counter { get; init; }
    public required IEnumerable<BinarySensorEntity> HomeTriggers { get; init; }
    public required IEnumerable<BinarySensorEntity> AwayTriggers { get; init; }
    public IEnumerable<BinarySensorEntity> DirectUnlockTriggers { get; init; } = [];

    /// <summary>
    /// When false, home triggers only mark the person as home and never unlock the door.
    /// </summary>
    public required bool UnlockOnHomeTrigger { get; init; }
}
