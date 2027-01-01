using System.Diagnostics.CodeAnalysis;

namespace HomeAutomation.apps.Helpers.Extensions.Entities;

public static class ClimateEntityExtensions
{
    public static bool IsDry([NotNullWhen(true)] this ClimateEntity? climate) =>
        climate.StateInvariant() is HaEntityStates.DRY;

    public static bool IsCool([NotNullWhen(true)] this ClimateEntity? climate) =>
        climate.StateInvariant() is HaEntityStates.COOL;

    public static bool IsOn([NotNullWhen(true)] this ClimateEntity? climate) =>
        climate.StateInvariant()
            is HaEntityStates.DRY
                or HaEntityStates.COOL
                or HaEntityStates.AUTO
                or HaEntityStates.FAN_ONLY
                or HaEntityStates.HEAT;
}
