using System.Linq;
using System.Reactive;
using HomeAutomation.apps.Area.Bedroom.Config;
using NetDaemon.Extensions.Scheduler;

namespace HomeAutomation.apps.Area.Bedroom.Automations;

public class ClimateAutomation(
    BedroomEntities entities,
    ClimateSettings settings,
    ILogger<ClimateAutomation> logger
) : ToggleableAutomation(entities.ClimateAutomation, logger)
{
    private readonly ClimateEntity _ac = entities.AirConditioner;
    private readonly SwitchEntity _fanAutomation = entities.Fan.MasterSwitch;
    private readonly BinarySensorEntity _presence = entities.Presence;
    private readonly BinarySensorEntity _door = entities.Door;
    private readonly BinarySensorEntity _house = entities.House;
    private readonly InputBooleanEntity _powerSavingMode = entities.PowerSavingMode;

    private int? _targetTemp;
    private bool _isSetByHand;

    protected override IEnumerable<IDisposable> GetPersistentAutomations()
    {
        yield return _presence
            .OnCleared(new(Hours: settings.Automation.MasterSwitchReenableWhenNoMotionHours))
            .Where(_ => MasterSwitch.IsOff())
            .Subscribe(_ => MasterSwitch.TurnOn());

        yield return MasterSwitch
            .OnTurnedOff(new(Hours: settings.Automation.MasterSwitchReenableAfterOffHours))
            .Subscribe(_ => MasterSwitch.TurnOn());
    }

    protected override IEnumerable<IDisposable> GetToggleableAutomations() =>
        [
            .. GetScheduleAutomations(),
            .. GetSensorAutomations(),
            .. GetAcAutomations(),
            .. GetHousePresenceAutomations(),
        ];

    protected override void RunInitialActions() => ResetToSchedule();

    private IEnumerable<IDisposable> GetScheduleAutomations() =>
        settings
            .GetTimeBlocks()
            .Select(block =>
                // A few minutes past the hour, so the new time block has clearly started
                SchedulerProvider.Current.ScheduleCron(
                    $"5 {block.HourStart} * * *",
                    () => ResetToSchedule()
                )
            );

    private IEnumerable<IDisposable> GetSensorAutomations()
    {
        yield return _door
            .OnOpened(new(Minutes: settings.Automation.DoorOpenReapplyMinutes))
            .Subscribe(_ => ApplySettings(canStartFan: false));

        yield return _door
            .OnClosed(new(StartImmediately: false))
            .Subscribe(_ => ApplySettings(canStartFan: false));

        yield return _presence
            .OnCleared(new(Minutes: settings.Automation.MotionClearedReapplyMinutes))
            .Subscribe(_ => ApplySettings());

        yield return _presence
            .OnOccupied(
                new(
                    StartImmediately: false,
                    Minutes: settings.Automation.MotionOccupiedReapplyMinutes
                )
            )
            .Subscribe(_ => ApplySettings());

        yield return _powerSavingMode
            .OnChanges(new(StartImmediately: false))
            .Subscribe(_ => ResetToSchedule(canStartFan: false));
    }

    private IEnumerable<IDisposable> GetAcAutomations()
    {
        // Someone is about to use the room, so it starts at the occupied temperature
        yield return _ac.StateChanges()
            .Where(e => e.Old?.State is HaEntityStates.OFF && e.New.IsAvailable())
            .Subscribe(_ => ResetToSchedule(isOccupied: true));

        // A temperature this automation did not ask for was set by hand, and stays until the next reset
        yield return _ac.StateAllChanges()
            .Where(IsTemperatureChange)
            .Subscribe(e => _isSetByHand = e.New?.Attributes?.Temperature != _targetTemp);

        yield return entities
            .AcFanModeToggle.OnPressed()
            .Subscribe(_ => _ac.SetFanMode(GetNextFanMode()));
    }

    private IEnumerable<IDisposable> GetHousePresenceAutomations()
    {
        var headingHome = entities.DanielPhone.StateChanges().Where(IsHeadingHome);

        yield return headingHome
            .Where(_ => _house.IsClear() && _ac.Is(HaEntityStates.OFF))
            .Subscribe(_ => _ac.TurnOn());

        yield return _house
            .OnOccupied(new(StartImmediately: false))
            .Where(e => WasEmptyLongEnough(e) && _ac.Is(HaEntityStates.OFF))
            .Subscribe(_ => _ac.TurnOn());

        // Heading home starts the wait again, so the AC also turns off if nobody arrives
        yield return Observable
            .Merge(
                _house.OnCleared().Select(_ => Unit.Default),
                headingHome.Select(_ => Unit.Default)
            )
            .Select(_ =>
                Observable.Timer(
                    TimeSpan.FromMinutes(settings.Automation.HouseVacantTurnOffMinutes),
                    SchedulerProvider.Current
                )
            )
            .Switch()
            .Where(_ => _house.IsClear())
            .Subscribe(_ => _ac.TurnOff());
    }

    /// <summary>Goes back to the scheduled temperature, also when it was changed by hand.</summary>
    private void ResetToSchedule(bool? isOccupied = null, bool canStartFan = true)
    {
        _isSetByHand = false;
        ApplySettings(isOccupied, canStartFan);
    }

    private void ApplySettings(bool? isOccupied = null, bool canStartFan = true)
    {
        if (!_ac.IsOn())
        {
            StopFanAssist();
            return;
        }

        if (_isSetByHand || _presence.IsUnavailable() || _presence.IsUnknown())
        {
            return;
        }

        var now = SchedulerProvider.Current.Now.LocalDateTime.TimeOfDay;
        var block = settings.GetTimeBlocks().FirstOrDefault(b => b.Contains(now));
        if (block is null)
        {
            return;
        }

        // Only a door that is known to be closed counts as closed
        var targetTemp = block.GetTemperature(
            isOccupied ?? _presence.IsOccupied(),
            isDoorOpen: !_door.Is(HaEntityStates.OFF)
        );
        if (_powerSavingMode.IsOn())
        {
            targetTemp += settings.PowerSavingTempOffsetC;
        }

        _targetTemp = targetTemp;
        ApplyFanAssist(targetTemp, canStartFan);

        if (!_ac.Is(block.Mode))
        {
            _ac.SetHvacMode(block.Mode);
        }

        if (_ac.Attributes?.Temperature != targetTemp)
        {
            Logger.LogDebug("Setting the AC to {TargetTemp}°C", targetTemp);
            _ac.SetTemperature(temperature: targetTemp);
        }
    }

    private void ApplyFanAssist(int targetTemp, bool canStartFan)
    {
        if (!_presence.IsOccupied() || targetTemp < settings.FanAssistAtOrAboveSetpointC)
        {
            StopFanAssist();
            return;
        }

        if (settings.EnableFanAssist && canStartFan && _fanAutomation.IsOff())
        {
            _fanAutomation.TurnOn();
        }
    }

    private void StopFanAssist()
    {
        if (settings.EnableFanAssist && _fanAutomation.IsOn())
        {
            _fanAutomation.TurnOff();
        }
    }

    private static bool IsTemperatureChange(
        StateChange<ClimateEntity, EntityState<ClimateAttributes>> e
    ) =>
        e.Old?.Attributes?.Temperature is { } oldTemp
        && e.New?.Attributes?.Temperature is { } newTemp
        && newTemp != oldTemp;

    private static bool IsHeadingHome(StateChange e) =>
        e.Old?.State is HaEntityStates.AWAY && e.New?.State is HaEntityStates.NEAR_HOME;

    private bool WasEmptyLongEnough(StateChange e) =>
        e.New?.LastChanged - e.Old?.LastChanged
        >= TimeSpan.FromMinutes(settings.Automation.HouseReturnMinVacantMinutes);

    private string GetNextFanMode()
    {
        string[] modes =
        [
            HaEntityStates.AUTO,
            HaEntityStates.LOW,
            HaEntityStates.MEDIUM,
            HaEntityStates.HIGH,
        ];

        return modes[(Array.IndexOf(modes, _ac.Attributes?.FanMode) + 1) % modes.Length];
    }
}
