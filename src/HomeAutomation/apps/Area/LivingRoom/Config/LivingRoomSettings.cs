using System.ComponentModel.DataAnnotations;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Area.LivingRoom.Config;

[AreaSettings("livingroom", "Living Room", "Living room automation settings")]
public sealed class LivingRoomSettings
{
    [Required]
    public LivingRoomAirQualitySettings AirQuality { get; init; } = new();

    [Required]
    public LivingRoomLightSettings Light { get; init; } = new();

    [Required]
    public LivingRoomFanSettings Fan { get; init; } = new();

    [Required]
    public LivingRoomTvSettings Tv { get; init; } = new();
}

public sealed class LivingRoomAirQualitySettings : IValidatableObject
{
    [Display(
        Name = "Clean Threshold PM2.5",
        Description = "PM2.5 value at or below which air quality is treated as clean."
    )]
    [Range(0, 100)]
    public int CleanThresholdPm25 { get; init; }

    [Display(
        Name = "Dirty Threshold PM2.5",
        Description = "PM2.5 value at or above which air quality is treated as dirty."
    )]
    [Range(1, 500)]
    public int DirtyThresholdPm25 { get; init; }

    [Display(
        Name = "Manual Override Reset (min)",
        Description = "Minutes before manual fan override is cleared."
    )]
    [Range(1, 180)]
    public int ManualOverrideResetMinutes { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DirtyThresholdPm25 < CleanThresholdPm25)
        {
            yield return new ValidationResult(
                "Dirty threshold must be greater than or equal to clean threshold.",
                [nameof(DirtyThresholdPm25)]
            );
        }
    }
}

public sealed class LivingRoomLightSettings : MotionLightSettings
{
    [Display(
        Name = "Dimming Brightness (%)",
        Description = "Brightness percentage used during dimming transitions."
    )]
    [Range(1, 100)]
    public int DimmingBrightnessPct { get; init; }

    [Display(
        Name = "Dimming Delay (s)",
        Description = "Seconds to wait before dimming lights after trigger."
    )]
    [Range(1, 300)]
    public int DimmingDelaySeconds { get; init; }

    [Display(
        Name = "TV-Off Reenable (min)",
        Description = "Minutes after TV turns off before re-enabling master switch automation."
    )]
    [Range(1, 240)]
    public int TvOffMasterSwitchReenableMinutes { get; init; }

    [Display(
        Name = "Kitchen Occupancy Delay (s)",
        Description = "Delay in seconds used when kitchen occupancy influences living room lights."
    )]
    [Range(1, 120)]
    public int KitchenOccupancyDelaySeconds { get; init; }
}

public sealed class LivingRoomFanSettings
{
    [Display(
        Name = "Motion On Delay (s)",
        Description = "Seconds to wait after motion before turning the living room fan on."
    )]
    [Range(1, 120)]
    public int MotionOnDelaySeconds { get; init; }

    [Display(
        Name = "Motion Off Delay (min)",
        Description = "Minutes to wait after motion clears before turning the living room fan off."
    )]
    [Range(1, 60)]
    public int MotionOffDelayMinutes { get; init; }
}

public sealed class LivingRoomTvSettings
{
    [Display(
        Name = "Brightness When Sala On (%)",
        Description = "TV brightness while the sala lights are on."
    )]
    [Range(1, 100)]
    public int BrightnessSalaOn { get; init; }

    [Display(
        Name = "Brightness When Only Kitchen On (%)",
        Description = "TV brightness while the kitchen lights are on and the sala lights are off."
    )]
    [Range(1, 100)]
    public int BrightnessKitchenOnly { get; init; }

    [Display(
        Name = "Brightness When Only Backlight On (%)",
        Description = "TV brightness while the sala and kitchen lights are off and the TV backlight is on."
    )]
    [Range(1, 100)]
    public int BrightnessBacklightOnly { get; init; }

    [Display(
        Name = "Brightness When All Off (%)",
        Description = "TV brightness while the sala lights, the kitchen lights and the TV backlight are all off."
    )]
    [Range(1, 100)]
    public int BrightnessDark { get; init; }
}
