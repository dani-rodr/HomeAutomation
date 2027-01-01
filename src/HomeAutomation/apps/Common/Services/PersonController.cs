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
    private readonly InputBooleanEntity _presence = person.Presence;
    private readonly CounterEntity _counter = person.Counter;
    private readonly ButtonEntity _toggle = person.ToggleLocation;
    private readonly Subject<string> _arrivedHomeSubject = new();
    private readonly Subject<string> _leftHomeSubject = new();

    // Phones and watches go quiet for a moment now and then
    private const int SEVERAL_DEVICES_GONE_IN_SECONDS = 30;
    private readonly LeftBehindDevices? _leftBehind = person.MayLeaveDevicesHome
        ? new([.. person.HomeTriggers])
        : null;

    public IObservable<string> OnArrived(BinaryDuration? duration = null) =>
        person
            .HomeTriggers.OnTurnedOn(duration)
            .Where(_ => _presence.IsOff())
            .Select(trigger => trigger.Entity.EntityId)
            .Where(entityId => _leftBehind?.IsArrival(entityId) ?? true)
            .Merge(_arrivedHomeSubject);

    public IObservable<string> OnDeparted(BinaryDuration? duration = null) =>
        person
            .AwayTriggers.OnTurnedOff(GoneDuration(duration))
            .Where(_ => _presence.IsOn())
            .Select(trigger => trigger.Entity.EntityId)
            .Merge(_leftHomeSubject);

    private BinaryDuration? GoneDuration(BinaryDuration? duration) =>
        _leftBehind is null
            ? duration
            : (duration ?? new()) with
            {
                Seconds = SEVERAL_DEVICES_GONE_IN_SECONDS,
            };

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
            _leftBehind?.PersonArrived();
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
            _leftBehind?.PersonLeft();
            _presence.TurnOff();
            _counter.Decrement();
        }
    }

    protected override IEnumerable<IDisposable> GetAutomations()
    {
        yield return _toggle.OnPressed().Subscribe(ToggleLocation);

        if (_leftBehind is not null)
        {
            _leftBehind.Start(isAway: _presence.IsOff());
            yield return person
                .HomeTriggers.OnTurnedOff(GoneDuration(new(StartImmediately: false)))
                .Subscribe(e => _leftBehind.DeviceLeft(e.Entity.EntityId));
        }
    }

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
