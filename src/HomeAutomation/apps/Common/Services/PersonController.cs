using System.Linq;
using System.Reactive.Subjects;

namespace HomeAutomation.apps.Common.Services;

public interface IPersonController : IAutomation
{
    void SetHome();
    void SetAway();
    string Name { get; }
    IObservable<string> OnArrived(BinaryDuration? duration = null);
    IObservable<string> OnDeparted(BinaryDuration? duration = null);

    /// <summary>
    /// Whether an arrival reported by <see cref="OnArrived"/> may unlock the door.
    /// </summary>
    bool ShouldUnlockOnArrival(string triggerEntityId);
}

public class PersonController(TrackedPerson person, ILogger logger)
    : AutomationBase(logger),
        IPersonController
{
    private const int LEFT_BEHIND_AFTER_MINUTES = 5;

    private readonly InputBooleanEntity _presence = person.Presence;
    private readonly CounterEntity _counter = person.Counter;
    private readonly ButtonEntity _toggle = person.ToggleLocation;
    private readonly Subject<string> _arrivedHomeSubject = new();
    private readonly Subject<string> _leftHomeSubject = new();

    // Devices that stayed home when the person left, so they can't bring the person back
    private volatile IReadOnlyList<string> _leftBehind = [];

    public IObservable<string> OnArrived(BinaryDuration? duration = null) =>
        person
            .HomeTriggers.OnTurnedOn(duration)
            .Where(_ => _presence.IsOff())
            .Where(HasReturned)
            .Select(trigger => trigger.Entity.EntityId)
            .Merge(_arrivedHomeSubject);

    public IObservable<string> OnDeparted(BinaryDuration? duration = null) =>
        person
            .AwayTriggers.OnTurnedOff(AtLeastMinimumAbsence(duration ?? new()))
            .Where(_ => _presence.IsOn())
            .Select(trigger => trigger.Entity.EntityId)
            .Merge(_leftHomeSubject);

    // The manual toggle reports the presence entity and always unlocks
    public bool ShouldUnlockOnArrival(string triggerEntityId) =>
        person.UnlockOnHomeTrigger || triggerEntityId == _presence.EntityId;

    public string Name => person.Name;

    public void SetHome()
    {
        if (_presence.IsOff())
        {
            Logger.LogInformation(
                "{PersonName} arrived home. Updating location and incrementing counter.",
                Name
            );
            _leftBehind = [];
            _presence.TurnOn();
            _counter.Increment();
        }
    }

    public void SetAway()
    {
        if (_presence.IsOn())
        {
            Logger.LogInformation(
                "{PersonName} left home. Updating location and decrementing counter.",
                Name
            );
            _presence.TurnOff();
            _counter.Decrement();
        }
    }

    protected override IEnumerable<IDisposable> GetAutomations() =>
        [
            _toggle.OnPressed().Subscribe(ToggleLocation),
            person
                .HomeTriggers.OnTurnedOff(new(Minutes: LEFT_BEHIND_AFTER_MINUTES))
                .Where(_ => _presence.IsOff())
                .Subscribe(_ => MarkDevicesLeftBehind()),
        ];

    private BinaryDuration AtLeastMinimumAbsence(BinaryDuration duration) =>
        duration with
        {
            Seconds = Math.Max(duration.Seconds, person.MinimumAbsenceSeconds),
        };

    private void MarkDevicesLeftBehind()
    {
        string[] stillHome =
        [
            .. person.HomeTriggers.Where(device => device.IsOn()).Select(device => device.EntityId),
        ];

        if (stillHome.Length == 0)
        {
            return;
        }

        Logger.LogDebug("{PersonName} left {Devices} at home", Name, stillHome);
        _leftBehind = [.. _leftBehind.Union(stillHome)];
    }

    private bool HasReturned(StateChange device) =>
        !_leftBehind.Contains(device.Entity.EntityId)
        && !WasGoneBriefly(device.Old?.LastChanged, device.New?.LastChanged);

    private bool WasGoneBriefly(DateTime? left, DateTime? returned) =>
        returned - left < TimeSpan.FromSeconds(person.MinimumAbsenceSeconds);

    private void ToggleLocation(StateChange e)
    {
        Logger.LogInformation("Toggle button pressed. Current state: {State}", _presence.State);
        if (_presence.IsOn())
        {
            SetAway();
            _leftHomeSubject.OnNext(_presence.EntityId);
        }
        else
        {
            SetHome();
            _arrivedHomeSubject.OnNext(_presence.EntityId);
        }
    }
}
