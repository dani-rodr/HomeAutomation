using System.ComponentModel.DataAnnotations;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Security.Config;

[AreaSettings("security", "Security", "Security automation settings")]
public sealed class SecuritySettings
{
    [Required]
    public SecurityPresenceSettings Presence { get; init; } = new();
}

public sealed class SecurityPresenceSettings
{
    [Display(
        Name = "Daniel Extra Away Wait (s)",
        Description = "Seconds to wait after Bermuda loses Daniel's phone before he counts as away."
    )]
    [Range(0, 300)]
    public int DanielMinimumAbsenceSeconds { get; init; }

    [Display(
        Name = "Athena Extra Away Wait (s)",
        Description = "Seconds to wait after Bermuda loses one of Athena's devices before she counts as away."
    )]
    [Range(0, 300)]
    public int AthenaMinimumAbsenceSeconds { get; init; }
}
