using System.Globalization;
using System.Text.RegularExpressions;
using HomeAutomation.apps.Area.LivingRoom.Config;

namespace HomeAutomation.apps.Area.LivingRoom.Automations;

/// <summary>
/// Sets the TV's brightness and the backlight behind it to the lights that are on around it.
/// </summary>
public partial class TvAutomation(
    LivingRoomEntities entities,
    LivingRoomTvSettings settings,
    IServices services,
    ILogger<TvAutomation> logger
) : ToggleableAutomation(entities.TvAutomation, logger)
{
    // TCL's own display service, as no Android setting changes the backlight of this TV
    public const string ReadBacklightCommand = "service call tcl_tv_display 101";

    // ADB needs a moment after the TV turns on. The second try is for when it was not ready yet, which shows by then
    private const int TvStartupSeconds = 10;
    private const int TvStartupRetrySeconds = 30;

    private LightEntity SalaLights => entities.Light.Light;
    private LightEntity KitchenLights => entities.Kitchen.Light;
    private LightEntity Backlight => entities.TvBacklight;
    private MediaPlayerEntity Tv => entities.Tv;

    private bool _pausedInTheDark;

    protected override IEnumerable<IDisposable> GetPersistentAutomations() =>
        [
            DisplayBrightnessSync.Start(entities.TvDisplay, Tv, ReadBrightnessAsync, Logger),
            MasterSwitch
                .OnTurnedOn(new(StartImmediately: false))
                .Subscribe(_ =>
                {
                    UpdateBacklight();
                    UpdateBrightness(WantsBacklight());
                }),
        ];

    protected override IEnumerable<IDisposable> GetToggleableAutomations() =>
        [
            SalaLights
                .OnChanges(new(StartImmediately: false, AllowFromUnavailable: false))
                .Subscribe(_ =>
                {
                    UpdateBacklight();
                    // The backlight takes a few seconds to follow
                    UpdateBrightness(WantsBacklight());
                }),
            KitchenLights
                .OnChanges(new(StartImmediately: false, AllowFromUnavailable: false))
                .Subscribe(_ => UpdateBrightness(Backlight.IsOn())),
            Backlight
                .OnChanges(new(StartImmediately: false, AllowFromUnavailable: false))
                .Subscribe(_ => UpdateBrightness(Backlight.IsOn())),
            Tv.StateChanges()
                .Where(e => IsOff(e.Old) != IsOff(e.New))
                .Subscribe(_ => UpdateBacklight()),
            SetBrightnessAfterTvStart(TvStartupSeconds),
            SetBrightnessAfterTvStart(TvStartupRetrySeconds),
            TurnOffSalaLightsOnResume(),
        ];

    private IDisposable SetBrightnessAfterTvStart(int seconds) =>
        entities
            .TvDisplay.OnTurnedOn(new(StartImmediately: false, Seconds: seconds))
            .Subscribe(_ => UpdateBrightness(WantsBacklight()));

    /// <summary>
    /// When the lights went on during a pause, they go off again once the TV plays.
    /// </summary>
    private IDisposable TurnOffSalaLightsOnResume() =>
        Tv.StateChanges()
            .Subscribe(e =>
            {
                if (Tv.IsOff())
                {
                    _pausedInTheDark = false;
                }
                else if (Tv.IsPaused() && e.Old?.State == HaEntityStates.PLAYING)
                {
                    _pausedInTheDark = SalaLights.IsOff();
                }
                else if (Tv.IsPlaying() && _pausedInTheDark)
                {
                    _pausedInTheDark = false;
                    SalaLights.TurnOff();
                }
            });

    private bool WantsBacklight() => !Tv.IsOff() && SalaLights.IsOff();

    private void UpdateBacklight()
    {
        if (WantsBacklight())
        {
            Backlight.TurnOn();
        }
        else
        {
            Backlight.TurnOff();
        }
    }

    private void UpdateBrightness(bool backlightOn)
    {
        // Turning on the display would also turn on the TV
        if (entities.TvDisplay.IsOff() || Tv.IsOff())
        {
            return;
        }

        var brightness =
            SalaLights.IsOn() ? settings.BrightnessSalaOn
            : KitchenLights.IsOn() ? settings.BrightnessKitchenOnly
            : backlightOn ? settings.BrightnessBacklightOnly
            : settings.BrightnessDark;

        if (entities.TvDisplay.BrightnessPercent() == brightness)
        {
            return;
        }

        Logger.LogDebug("Setting TV brightness to {Brightness}%", brightness);
        entities.TvDisplay.TurnOn(brightnessPct: brightness);
    }

    private async Task<int?> ReadBrightnessAsync()
    {
        var answers = await services.Androidtv.AdbCommandAsync(
            ServiceTarget.FromEntity(entities.TvAdb.EntityId),
            ReadBacklightCommand
        );

        return
            answers?.TryGetProperty(entities.TvAdb.EntityId, out var answer) == true
            && answer.TryGetProperty("adb_response", out var text)
            && BacklightAnswer().Match(text.GetString() ?? "") is { Success: true } match
            ? int.Parse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture)
            : null;
    }

    private static bool IsOff(EntityState? state) =>
        state?.State is null or HaEntityStates.OFF or HaEntityStates.UNAVAILABLE;

    /// <summary>"Result: Parcel(00000000 0000002f ...)": no error, then the value as a hex number.</summary>
    [GeneratedRegex(@"Parcel\(\s*0{8} ([0-9a-f]{8})")]
    private static partial Regex BacklightAnswer();
}
