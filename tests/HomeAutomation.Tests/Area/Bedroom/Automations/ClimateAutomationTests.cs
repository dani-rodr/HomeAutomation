using HomeAutomation.apps.Area.Bedroom;
using HomeAutomation.apps.Area.Bedroom.Automations;
using HomeAutomation.apps.Area.Bedroom.Config;

namespace HomeAutomation.Tests.Area.Bedroom.Automations;

public class ClimateAutomationTests : AutomationTestBase<ClimateAutomation>
{
    private readonly BedroomEntities _entities;
    private ClimateAutomation? _automation;

    private string Ac => _entities.AirConditioner.EntityId;
    private string FanAutomation => _entities.Fan.MasterSwitch.EntityId;

    public ClimateAutomationTests()
    {
        _entities = HaContext.CreateEntities<BedroomEntities>();

        HaContext.SetEntityState(Ac, "cool");
        HaContext.SetEntityState(_entities.Presence.EntityId, "on");
        HaContext.SetEntityState(_entities.Door.EntityId, "on");
        HaContext.SetEntityState(_entities.House.EntityId, "on");
        HaContext.SetEntityState(_entities.PowerSavingMode.EntityId, "off");
        HaContext.SetEntityState(FanAutomation, "off");
        HaContext.SetEntityState(_entities.ClimateAutomation.EntityId, "on");
    }

    #region Temperature

    [Theory]
    [InlineData(10, "on", "off", 24)]
    [InlineData(10, "on", "on", 25)]
    [InlineData(10, "off", "on", 27)]
    [InlineData(19, "on", "off", 23)]
    [InlineData(19, "on", "on", 25)]
    [InlineData(2, "on", "off", 22)]
    [InlineData(2, "on", "on", 24)]
    [InlineData(2, "off", "on", 26)]
    public void Start_Should_SetTemperatureForTimeRoomAndDoor(
        int hour,
        string presence,
        string door,
        double expected
    )
    {
        HaContext.SetEntityState(_entities.Presence.EntityId, presence);
        HaContext.SetEntityState(_entities.Door.EntityId, door);

        Start(hour, keepServiceCalls: true);

        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: expected);
    }

    [Theory]
    [InlineData("unavailable")]
    [InlineData("unknown")]
    public void DoorSensorMissing_Should_CountAsOpen(string door)
    {
        HaContext.SetEntityState(_entities.Door.EntityId, door);

        Start(keepServiceCalls: true);

        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: 25);
    }

    [Theory]
    [InlineData("unavailable")]
    [InlineData("unknown")]
    public void PresenceSensorMissing_Should_KeepTemperature(string presence)
    {
        HaContext.SetEntityState(_entities.Presence.EntityId, presence);

        Start(keepServiceCalls: true);

        HaContext.ShouldNeverHaveCalledClimate(Ac);
    }

    [Theory]
    [InlineData(4, 25)]
    [InlineData(17, 25)]
    [InlineData(23, 24)]
    public void NewTimeBlock_Should_SetItsTemperature(int hour, double expected)
    {
        Start(hour);

        HaContext.AdvanceTimeByMinutes(65);

        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: expected);
    }

    [Fact]
    public void RoomEmpty_Should_WaitBeforeRaisingTemperature()
    {
        Start();

        HaContext.SimulateStateChange(_entities.Presence.EntityId, "on", "off");
        HaContext.AdvanceTimeByMinutes(9);
        HaContext.ShouldNeverHaveCalledClimate(Ac);

        HaContext.AdvanceTimeByMinutes(1);
        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: 27);
    }

    [Fact]
    public void RoomOccupied_Should_WaitBeforeLoweringTemperature()
    {
        HaContext.SetEntityState(_entities.Presence.EntityId, "off");
        Start();

        HaContext.SimulateStateChange(_entities.Presence.EntityId, "off", "on");
        HaContext.AdvanceTimeByMinutes(4);
        HaContext.ShouldNeverHaveCalledClimate(Ac);

        HaContext.AdvanceTimeByMinutes(1);
        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: 25);
    }

    [Fact]
    public void DoorClosed_Should_SetComfortTemperature()
    {
        Start();

        HaContext.SimulateStateChange(_entities.Door.EntityId, "on", "off");

        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: 24);
    }

    [Fact]
    public void DifferentMode_Should_SetModeBeforeTemperature()
    {
        HaContext.SetEntityState(Ac, "dry");

        Start(keepServiceCalls: true);

        HaContext
            .ServiceCalls.Select(call => $"{call.Domain}.{call.Service}")
            .Should()
            .ContainInOrder("climate.set_hvac_mode", "climate.set_temperature");
    }

    [Fact]
    public void AcOff_Should_StayOff()
    {
        HaContext.SetEntityState(Ac, "off");
        Start();

        HaContext.SimulateStateChange(_entities.Door.EntityId, "on", "off");

        HaContext.ShouldNeverHaveCalledClimate(Ac);
    }

    [Fact]
    public void AcTurnedOn_Should_SetOccupiedTemperatureRightAway()
    {
        HaContext.SetEntityState(Ac, "off");
        HaContext.SetEntityState(_entities.Presence.EntityId, "off");
        Start();

        HaContext.SimulateStateChange(Ac, "off", "cool");

        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: 25);
    }

    #endregion

    #region Power saving

    [Theory]
    [InlineData(10, "on", 26)]
    [InlineData(10, "off", 28)]
    [InlineData(2, "on", 25)]
    public void PowerSavingOn_Should_RaiseTemperatureAtAnyTime(
        int hour,
        string presence,
        double expected
    )
    {
        HaContext.SetEntityState(_entities.Presence.EntityId, presence);
        Start(hour);

        HaContext.SimulateStateChange(_entities.PowerSavingMode.EntityId, "off", "on");

        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: expected);
    }

    [Fact]
    public void PowerSavingOff_Should_GoBackToNormalTemperature()
    {
        HaContext.SetEntityState(_entities.PowerSavingMode.EntityId, "on");
        Start();

        HaContext.SimulateStateChange(_entities.PowerSavingMode.EntityId, "on", "off");

        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: 25);
    }

    #endregion

    #region Temperature set by hand

    [Fact]
    public void SetByHand_Should_StayWhenRoomOrDoorChanges()
    {
        Start();
        ChangeTemperature(25, 22);

        HaContext.SimulateStateChange(_entities.Door.EntityId, "on", "off");
        HaContext.SimulateStateChange(_entities.Presence.EntityId, "on", "off");
        HaContext.AdvanceTimeByMinutes(10);

        HaContext.ShouldNeverHaveCalledClimate(Ac);
    }

    [Fact]
    public void SetByHand_Should_EndAtNextTimeBlock()
    {
        Start(hour: 17);
        ChangeTemperature(25, 22);

        HaContext.AdvanceTimeByMinutes(65);

        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: 25);
    }

    [Fact]
    public void SetByHand_Should_EndWhenPowerSavingChanges()
    {
        Start();
        ChangeTemperature(25, 22);

        HaContext.SimulateStateChange(_entities.PowerSavingMode.EntityId, "off", "on");

        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: 26);
    }

    [Fact]
    public void SetByHand_Should_EndWhenSetBackToSchedule()
    {
        Start();
        ChangeTemperature(25, 22);
        ChangeTemperature(22, 25);

        HaContext.SimulateStateChange(_entities.Door.EntityId, "on", "off");

        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: 24);
    }

    [Fact]
    public void SetByAutomation_ShouldNot_CountAsByHand()
    {
        Start();
        ChangeTemperature(27, 25);

        HaContext.SimulateStateChange(_entities.Door.EntityId, "on", "off");

        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: 24);
    }

    #endregion

    #region Leaving and coming home

    [Fact]
    public void HouseEmpty_Should_TurnOffAcAfterWait()
    {
        Start();

        HaContext.SimulateStateChange(_entities.House.EntityId, "on", "off");
        HaContext.AdvanceTimeByMinutes(29);
        HaContext.ShouldNotHaveCalledService("climate", "turn_off", Ac);

        HaContext.AdvanceTimeByMinutes(1);
        HaContext.ShouldHaveCalledClimateTurnOff(Ac);
    }

    [Fact]
    public void BackBeforeWaitEnds_ShouldNot_TurnOffAc()
    {
        Start();

        HaContext.SimulateStateChange(_entities.House.EntityId, "on", "off");
        HaContext.AdvanceTimeByMinutes(10);
        HaContext.SimulateStateChange(_entities.House.EntityId, "off", "on");
        HaContext.AdvanceTimeByMinutes(30);

        HaContext.ShouldNotHaveCalledService("climate", "turn_off", Ac);
    }

    [Theory]
    [InlineData(20, true)]
    [InlineData(19, false)]
    public void ComingHome_Should_TurnOnAcOnlyAfterLongAbsence(int minutesAway, bool turnsOn)
    {
        HaContext.SetEntityState(Ac, "off");
        HaContext.SetEntityState(_entities.House.EntityId, "off");
        Start();

        HaContext.SetEntityState(_entities.House.EntityId, "on");
        var left = new DateTime(2027, 1, 1, 8, 0, 0, DateTimeKind.Utc);
        HaContext.EmitStateChange(
            new StateChange(
                _entities.House,
                new EntityState { State = "off", LastChanged = left },
                new EntityState { State = "on", LastChanged = left.AddMinutes(minutesAway) }
            )
        );

        HaContext
            .ServiceCalls.Any(call => call is { Domain: "climate", Service: "turn_on" })
            .Should()
            .Be(turnsOn);
    }

    [Theory]
    [InlineData("off", "off", "not_home", "Near Home", true)]
    [InlineData("on", "off", "not_home", "Near Home", false)]
    [InlineData("off", "cool", "not_home", "Near Home", false)]
    [InlineData("off", "off", "home", "Near Home", false)]
    [InlineData("off", "off", "Near Home", "not_home", false)]
    public void NearHome_Should_TurnOnAcOnlyWhenArrivingToEmptyHouse(
        string house,
        string ac,
        string from,
        string to,
        bool turnsOn
    )
    {
        HaContext.SetEntityState(Ac, ac);
        HaContext.SetEntityState(_entities.House.EntityId, house);
        Start();

        HaContext.SimulateStateChange(_entities.DanielPhone.EntityId, from, to);

        HaContext
            .ServiceCalls.Any(call => call is { Domain: "climate", Service: "turn_on" })
            .Should()
            .Be(turnsOn);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void NearHome_Should_TurnAcOffAgainOnlyIfNobodyArrives(bool arrives, bool turnsOff)
    {
        HaContext.SetEntityState(Ac, "off");
        Start();
        HaContext.SimulateStateChange(_entities.House.EntityId, "on", "off");
        HaContext.AdvanceTimeByMinutes(25);

        HaContext.SimulateStateChange(_entities.DanielPhone.EntityId, "not_home", "Near Home");
        HaContext.AdvanceTimeByMinutes(10);
        HaContext.ShouldNotHaveCalledService("climate", "turn_off", Ac);

        if (arrives)
        {
            HaContext.SimulateStateChange(_entities.House.EntityId, "off", "on");
        }
        HaContext.AdvanceTimeByMinutes(20);

        HaContext
            .ServiceCalls.Any(call => call is { Domain: "climate", Service: "turn_off" })
            .Should()
            .Be(turnsOff);
    }

    #endregion

    #region Fan assist

    [Fact]
    public void FanAssistDisabled_ShouldNot_TouchFanAutomation()
    {
        HaContext.SetEntityState(FanAutomation, "on");
        Start(keepServiceCalls: true);

        HaContext.SimulateStateChange(_entities.Presence.EntityId, "on", "off");
        HaContext.AdvanceTimeByMinutes(10);
        HaContext.SimulateStateChange(Ac, "cool", "off");
        HaContext.SimulateStateChange(_entities.Door.EntityId, "on", "off");

        HaContext.ShouldNeverHaveCalledSwitch(FanAutomation);
    }

    [Fact]
    public void FanAssist_Should_TurnOnAtThreshold()
    {
        Start(enableFanAssist: true, keepServiceCalls: true);

        HaContext.ShouldHaveCalledSwitchTurnOn(FanAutomation);
    }

    [Fact]
    public void FanAssist_Should_TurnOffWhenRoomIsEmpty()
    {
        HaContext.SetEntityState(FanAutomation, "on");
        Start(enableFanAssist: true);

        HaContext.SimulateStateChange(_entities.Presence.EntityId, "on", "off");
        HaContext.AdvanceTimeByMinutes(10);

        HaContext.ShouldHaveCalledSwitchTurnOff(FanAutomation);
    }

    [Fact]
    public void FanAssist_WhenPowerSavingChanges_ShouldNot_StartFan()
    {
        Start(enableFanAssist: true);

        HaContext.SimulateStateChange(_entities.PowerSavingMode.EntityId, "off", "on");

        HaContext.ShouldNeverHaveCalledSwitch(FanAutomation);
    }

    #endregion

    #region Master switch

    [Fact]
    public void MasterSwitchOff_Should_StopChangingTheAc()
    {
        Start();
        HaContext.SimulateStateChange(_entities.ClimateAutomation.EntityId, "on", "off");

        HaContext.SimulateStateChange(_entities.Door.EntityId, "on", "off");
        HaContext.SimulateStateChange(_entities.PowerSavingMode.EntityId, "off", "on");

        HaContext.ShouldNeverHaveCalledClimate(Ac);
    }

    [Fact]
    public void MasterSwitchOn_Should_SetTemperatureRightAway()
    {
        Start();
        HaContext.SimulateStateChange(_entities.ClimateAutomation.EntityId, "on", "off");

        HaContext.SimulateStateChange(_entities.ClimateAutomation.EntityId, "off", "on");

        HaContext.ShouldHaveCalledClimateSetTemperature(Ac, expectedTemperature: 25);
    }

    [Fact]
    public void MasterSwitchOff_Should_TurnBackOnAfterRoomIsEmptyForOneHour()
    {
        Start();
        HaContext.SimulateStateChange(_entities.ClimateAutomation.EntityId, "on", "off");

        HaContext.SimulateStateChange(_entities.Presence.EntityId, "on", "off");
        HaContext.ShouldNeverHaveCalledSwitch(_entities.ClimateAutomation.EntityId);
        HaContext.AdvanceTimeByHours(1);

        HaContext.ShouldHaveCalledSwitchTurnOn(_entities.ClimateAutomation.EntityId);
    }

    #endregion

    private void Start(int hour = 10, bool enableFanAssist = false, bool keepServiceCalls = false)
    {
        var localTime = new DateTime(2027, 1, 1, hour, 0, 0, DateTimeKind.Local);
        HaContext.AdvanceTimeTo(new DateTimeOffset(localTime).ToUniversalTime());

        _automation = new ClimateAutomation(
            _entities,
            CreateSettings(enableFanAssist),
            Logger.Object
        );
        _automation.StartAutomation();

        if (!keepServiceCalls)
        {
            // The door was already open, which applies the settings once more after 5 minutes
            HaContext.AdvanceTimeByMinutes(5);
            HaContext.ClearServiceCalls();
        }
    }

    private void ChangeTemperature(double from, double to) =>
        HaContext.EmitStateChange(
            StateChangeHelpers.CreateClimateTemperatureChange(
                _entities.AirConditioner,
                "cool",
                "cool",
                from,
                to
            )
        );

    private static ClimateSettings CreateSettings(bool enableFanAssist) =>
        new()
        {
            Sunrise = new ClimateSetting(25, 24, 27, "cool", 5, 18),
            Sunset = new ClimateSetting(25, 23, 27, "cool", 18, 0),
            Midnight = new ClimateSetting(24, 22, 26, "cool", 0, 5),
            PowerSavingTempOffsetC = 1,
            EnableFanAssist = enableFanAssist,
            FanAssistAtOrAboveSetpointC = 25,
            Automation = TestAreaSettings.ClimateAutomation,
        };

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _automation?.Dispose();
        }

        base.Dispose(disposing);
    }
}
