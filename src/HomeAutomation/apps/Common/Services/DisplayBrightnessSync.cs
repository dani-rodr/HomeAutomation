namespace HomeAutomation.apps.Common.Services;

/// <summary>
/// Shows a TV's real backlight on its light. The TVs do not report a change made with the remote, so they are asked
/// when they turn on, when the source changes (an input can have its own picture settings) and every few minutes.
/// </summary>
public static class DisplayBrightnessSync
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SourceDelay = TimeSpan.FromSeconds(5);
    private const int StartupSeconds = 15;

    /// <param name="display">The light that controls the backlight.</param>
    /// <param name="tv">The TV the display belongs to.</param>
    /// <param name="readPercent">Asks the TV for its backlight (1-100), or null when it gave no answer.</param>
    /// <param name="logger">Logger of the calling automation.</param>
    public static IDisposable Start(
        LightEntity display,
        MediaPlayerEntity tv,
        Func<Task<int?>> readPercent,
        ILogger logger
    ) =>
        Observable
            .Merge(
                Observable.Interval(Interval, SchedulerProvider.Current).Select(_ => true),
                display.OnTurnedOn(new(Seconds: StartupSeconds)).Select(_ => true),
                tv.StateAllChanges()
                    .Where(e => e.Old?.Attributes?.Source != e.New?.Attributes?.Source)
                    .Throttle(SourceDelay, SchedulerProvider.Current)
                    .Select(_ => true)
            )
            .Where(_ => display.IsOn())
            .SubscribeAsync(async _ =>
            {
                try
                {
                    await SyncAsync(display, readPercent, logger);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Could not read the brightness of {Tv}", tv.EntityId);
                }
            });

    private static async Task SyncAsync(
        LightEntity display,
        Func<Task<int?>> readPercent,
        ILogger logger
    )
    {
        var before = display.BrightnessPercent();
        var actual = await readPercent();

        // A change made while the TV was answering is newer than its answer
        if (actual is not > 0 || actual == before || display.BrightnessPercent() != before)
        {
            return;
        }

        logger.LogDebug(
            "{Display} is at {Actual}%, not {Before}%",
            display.EntityId,
            actual,
            before
        );
        display.TurnOn(brightnessPct: actual.Value);
    }
}
