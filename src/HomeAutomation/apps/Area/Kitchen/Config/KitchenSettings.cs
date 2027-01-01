using System.ComponentModel.DataAnnotations;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Area.Kitchen.Config;

[AreaSettings("kitchen", "Kitchen", "Kitchen automation settings")]
public sealed class KitchenSettings
{
    [Required]
    public KitchenCookingSettings Cooking { get; init; } = new();

    [Required]
    public KitchenLightSettings Light { get; init; } = new();
}

public sealed class KitchenCookingSettings
{
    [Display(
        Name = "Boiling Auto-Off (min)",
        Description = "Maximum minutes the boiler can stay active before auto shut-off."
    )]
    [Range(1, 180)]
    public int BoilingAutoOffMinutes { get; init; }

    [Display(
        Name = "Boiling Power Threshold (W)",
        Description = "Power level in watts that indicates boiling mode is active."
    )]
    [Range(500, 5000)]
    public int BoilingPowerThresholdWatts { get; init; }
}

public sealed class KitchenLightSettings : MotionLightSettings
{
    [Display(
        Name = "Motion On Delay (s)",
        Description = "Seconds to wait after kitchen motion before turning lights on."
    )]
    [Range(0, 120)]
    public int MotionOnDelaySeconds { get; init; }
}
