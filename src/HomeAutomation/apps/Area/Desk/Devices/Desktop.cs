namespace HomeAutomation.apps.Area.Desk.Devices;

public class Desktop(DeskEntities entities, IEventHandler eventHandler, ILogger<Desktop> logger)
    : ComputerBase(eventHandler, logger),
        IDesktop
{
    protected override string ShowEvent { get; } = "show_pc";
    protected override string HideEvent { get; } = "hide_pc";
    private readonly SwitchEntity power = entities.DesktopPower;

    public override bool IsOn() => power.IsOn();

    public override IObservable<bool> StateChanges() =>
        Observable.Merge(
            power.OnTurnedOn(new(StartImmediately: false)).Select(_ => true),
            power.OnTurnedOff(new(StartImmediately: false, Seconds: 1)).Select(_ => false)
        );

    protected override IEnumerable<IDisposable> GetAutomations() => [];

    public override void TurnOff() => power.TurnOff();

    public override void TurnOn() => power.TurnOn();
}
