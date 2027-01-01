using HomeAutomation.apps.Area.LivingRoom;
using HomeAutomation.apps.Area.LivingRoom.Automations;
using HomeAutomation.apps.Area.LivingRoom.Config;

namespace HomeAutomation.Tests.Area.LivingRoom.Automations;

public class TvAutomationTests : AutomationTestBase<TvAutomation>
{
    private readonly LivingRoomEntities _entities;

    private string Sala => _entities.Light.Light.EntityId;
    private string Kitchen => _entities.Kitchen.Light.EntityId;
    private string Backlight => _entities.TvBacklight.EntityId;
    private string Tv => _entities.Tv.EntityId;
    private string Display => _entities.TvDisplay.EntityId;

    public TvAutomationTests()
    {
        _entities = HaContext.CreateEntities<LivingRoomEntities>();
        foreach (var light in new[] { Sala, Kitchen, Backlight })
        {
            HaContext.SetEntityState(light, HaEntityStates.OFF);
        }
        HaContext.SetEntityState(Tv, HaEntityStates.PLAYING);
        HaContext.SetEntityState(Display, HaEntityStates.ON);

        StartAutomation(
            new TvAutomation(
                _entities,
                new LivingRoomTvSettings
                {
                    BrightnessSalaOn = 80,
                    BrightnessKitchenOnly = 50,
                    BrightnessBacklightOnly = 35,
                    BrightnessDark = 20,
                },
                new Services(HaContext),
                Logger.Object
            ),
            _entities.TvAutomation.EntityId
        );
    }

    [Fact]
    public void SalaLightsOn_ShouldBrightenTv_AndTurnOffBacklight()
    {
        HaContext.SimulateStateChange(Sala, "off", "on");

        HaContext.ShouldHaveCalledLightTurnOff(Backlight);
        Brightness().Should().Be(80);
    }

    [Fact]
    public void SalaLightsOff_ShouldTurnOnBacklight_AndNotGoDarkMeanwhile()
    {
        HaContext.SetEntityState(Sala, HaEntityStates.ON);

        HaContext.SimulateStateChange(Sala, "on", "off");

        HaContext.ShouldHaveCalledLightTurnOn(Backlight);
        Brightness().Should().Be(35);
    }

    [Theory]
    [InlineData("on", "on", "off", 80)]
    [InlineData("on", "off", "off", 80)]
    [InlineData("off", "on", "on", 50)]
    [InlineData("off", "off", "on", 35)]
    [InlineData("off", "off", "off", 20)]
    public void Brightness_ShouldFollowTheLightsThatAreOn(
        string sala,
        string kitchen,
        string backlight,
        int expected
    )
    {
        HaContext.SetEntityState(Sala, sala);
        HaContext.SetEntityState(Backlight, backlight);

        HaContext.SimulateStateChange(Kitchen, kitchen == "on" ? "off" : "on", kitchen);

        Brightness().Should().Be(expected);
    }

    [Fact]
    public void BacklightTurnedOffByHand_ShouldDimToDark()
    {
        HaContext.SimulateStateChange(Backlight, "on", "off");

        Brightness().Should().Be(20);
    }

    [Fact]
    public void BrightnessAlreadyRight_ShouldNotBeSetAgain()
    {
        HaContext.SetEntityAttributes(Display, new { brightness = 51 });

        HaContext.SimulateStateChange(Kitchen, "on", "off");

        HaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void TvOff_ShouldOnlyTurnOffBacklight()
    {
        HaContext.SetEntityState(Display, HaEntityStates.OFF);
        HaContext.SimulateStateChange(Tv, "playing", "off");
        HaContext.SimulateStateChange(Kitchen, "off", "on");

        HaContext.ShouldHaveCalledLightTurnOff(Backlight);
        HaContext.ServiceCalls.Should().ContainSingle();
    }

    [Fact]
    public void TvOn_InTheDark_ShouldTurnOnBacklight_AndSetBrightnessOnceAdbIsReady()
    {
        HaContext.SetEntityState(Tv, HaEntityStates.OFF);
        HaContext.SimulateStateChange(Tv, "off", "idle");
        HaContext.SimulateStateChange(Display, "off", "on");

        HaContext.ShouldHaveCalledLightTurnOn(Backlight);
        Brightness().Should().BeNull();

        HaContext.AdvanceTimeBySeconds(10);
        Brightness().Should().Be(35);
    }

    [Fact]
    public void LightsTurnedOnDuringPause_ShouldGoOffWhenPlaying()
    {
        HaContext.SimulateStateChange(Tv, "playing", "paused");
        HaContext.SimulateStateChange(Sala, "off", "on");
        HaContext.ClearServiceCalls();

        HaContext.SimulateStateChange(Tv, "paused", "playing");
        HaContext.ShouldHaveCalledLightTurnOff(Sala);

        HaContext.ClearServiceCalls();
        HaContext.SimulateStateChange(Tv, "idle", "playing");
        HaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void PausedWithLightsOn_ShouldKeepThemOnWhenPlaying()
    {
        HaContext.SetEntityState(Sala, HaEntityStates.ON);

        HaContext.SimulateStateChange(Tv, "playing", "paused");
        HaContext.SimulateStateChange(Tv, "paused", "playing");

        HaContext.ShouldHaveNoServiceCalls();
    }

    [Fact]
    public void AutomationOff_ShouldLeaveEverythingAlone_ButStillReadBrightness()
    {
        HaContext.SimulateStateChange(_entities.TvAutomation.EntityId, "on", "off");

        HaContext.SimulateStateChange(Sala, "off", "on");
        HaContext.ShouldHaveNoServiceCalls();

        TvAnswers("Result: Parcel(\t00000000 0000002f   '..../...')");
        HaContext.AdvanceTimeByMinutes(5);
        Brightness().Should().Be(47);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Result: Parcel(Error: 0xffffffc3 \"No data available\")")]
    public void UnusableAnswer_ShouldBeIgnored(string answer)
    {
        TvAnswers(answer);

        HaContext.AdvanceTimeByMinutes(5);

        Brightness().Should().BeNull();
    }

    [Fact]
    public void AutomationTurnedOn_ShouldApplyAtOnce()
    {
        HaContext.SimulateStateChange(_entities.TvAutomation.EntityId, "on", "off");
        HaContext.ClearServiceCalls();

        HaContext.SimulateStateChange(_entities.TvAutomation.EntityId, "off", "on");

        HaContext.ShouldHaveCalledLightTurnOn(Backlight);
        Brightness().Should().Be(35);
    }

    private void TvAnswers(string answer) =>
        HaContext.SetServiceResponse(
            "androidtv",
            "adb_command",
            TvAutomation.ReadBacklightCommand,
            new Dictionary<string, object>
            {
                [_entities.TvAdb.EntityId] = new { adb_response = answer },
            }
        );

    private long? Brightness() =>
        HaContext
            .GetServiceCalls("light")
            .Where(c => c.Target?.EntityIds?.Contains(Display) == true)
            .Select(c => (c.Data as LightTurnOnParameters)?.BrightnessPct)
            .LastOrDefault();
}
