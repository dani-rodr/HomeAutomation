namespace HomeAutomation.apps.Area.Desk.Automations;

/// <summary>
/// Turns the monitor on and off with the desktop, and keeps its light at the brightness the monitor really has.
/// </summary>
public class DisplayAutomation(
    DeskEntities entities,
    IDesktop desktop,
    IServices services,
    ILogger<DisplayAutomation> logger
) : ToggleableAutomation(entities.Light.MasterSwitch, logger)
{
    public const string PcSource = "HDMI 1";
    public const string ReadSettingsCommand = "settings/getSystemSettings";

    // The TV switches to the desktop right after it starts, which turns the screen on again
    private static readonly TimeSpan SourceDelay = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan StartLimit = TimeSpan.FromMinutes(1);

    protected override IEnumerable<IDisposable> GetPersistentAutomations() =>
        [
            desktop
                .StateChanges()
                .DistinctUntilChanged()
                .Subscribe(isOn =>
                {
                    if (isOn)
                    {
                        ShowPc();
                    }
                    else
                    {
                        TurnOffDisplay();
                    }
                }),
            desktop.OnShowRequested().Subscribe(_ => ShowPc()),
            desktop
                .OnHideRequested()
                .Subscribe(_ =>
                {
                    TurnOffDisplay();
                    desktop.TurnOff();
                }),
            DisplayBrightnessSync.Start(
                entities.Light.Light,
                entities.Display,
                ReadBrightnessAsync,
                Logger
            ),
        ];

    protected override IEnumerable<IDisposable> GetToggleableAutomations() =>
        [KeepScreenOffAtEmptyDesk()];

    /// <summary>
    /// When the desktop starts the TV while nobody is at the desk. Motion turns the screen on later.
    /// </summary>
    private IDisposable KeepScreenOffAtEmptyDesk() =>
        desktop
            .StateChanges()
            .Select(isOn =>
                isOn && entities.Display.IsOff()
                    ? entities
                        .Display.OnTurnedOn(new(StartImmediately: false))
                        .Take(1)
                        .TakeUntil(Observable.Timer(StartLimit, SchedulerProvider.Current))
                        .Delay(SourceDelay, SchedulerProvider.Current)
                    : Observable.Empty<
                        StateChange<MediaPlayerEntity, EntityState<MediaPlayerAttributes>>
                    >()
            )
            .Switch()
            .Where(_ => entities.Light.Presence.IsClear())
            .Subscribe(_ =>
            {
                Logger.LogDebug("Nobody at the desk, turning off the screen.");
                entities.Light.Light.TurnOff();
            });

    private async Task<int?> ReadBrightnessAsync()
    {
        var answers = await services.Webostv.CommandAsync(
            entities.DisplayRemote.EntityId,
            ReadSettingsCommand,
            new { category = "picture", keys = new[] { "backlight" } }
        );

        return
            answers?.TryGetProperty(entities.DisplayRemote.EntityId, out var answer) == true
            && answer.TryGetProperty("settings", out var settings)
            && settings.TryGetProperty("backlight", out var backlight)
            && int.TryParse(backlight.ToString(), out var percent)
            ? percent
            : null;
    }

    private void ShowPc()
    {
        Logger.LogDebug("Switching display to PC. Desktop: {Desktop}", desktop.IsOn());
        entities.Display.SelectSource(PcSource);
    }

    private void TurnOffDisplay()
    {
        Logger.LogDebug("Turning off display. Desktop: {Desktop}", desktop.IsOn());
        entities.Display.TurnOff();
    }
}
