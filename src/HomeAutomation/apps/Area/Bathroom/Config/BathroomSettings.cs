using System.ComponentModel.DataAnnotations;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Area.Bathroom.Config;

[AreaSettings("bathroom", "Bathroom", "Bathroom automation settings")]
public sealed class BathroomSettings
{
    [Required]
    public BathroomLightSettings Light { get; init; } = new();
}

public sealed class BathroomLightSettings : MotionLightSettings
{
    [Display(
        Name = "Master Switch Re-enable Delay (s)",
        Description = "Seconds the bathroom must stay occupied before its master switch turns back on."
    )]
    [Range(0, 30)]
    public int MotionOnDelaySeconds { get; init; }

    [Display(
        Name = "Master Switch Re-enable Window (min)",
        Description = "Minutes after the master switch turns off during which bathroom presence can turn it back on. After that, only pantry motion or the switch itself can."
    )]
    [Range(1, 60)]
    public int MasterSwitchDisableDelayMinutes { get; init; }
}
