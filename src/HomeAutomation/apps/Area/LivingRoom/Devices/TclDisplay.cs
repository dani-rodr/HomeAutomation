namespace HomeAutomation.apps.Area.LivingRoom.Devices;

public class TclDisplay(LivingRoomEntities entities, ILogger<TclDisplay> logger)
    : MediaPlayerBase(entities.Tv, logger),
        ITclDisplay
{
    protected override Dictionary<string, string> ExtendedSources => [];
}
