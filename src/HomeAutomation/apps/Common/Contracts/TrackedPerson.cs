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

    /// <summary>
    /// Set when the person carries several devices and may leave some at home. Any one of them
    /// leaving marks the person away, and only a device that left can bring them back.
    /// </summary>
    public bool MayLeaveDevicesHome { get; init; }

    /// <summary>
    /// When false, home triggers only mark the person as home and never unlock the door.
    /// </summary>
    public required bool UnlockOnHomeTrigger { get; init; }
}
