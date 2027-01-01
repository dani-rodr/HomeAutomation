using HomeAutomation.apps.Common.Contracts;
using HomeAutomation.apps.Common.Services;

namespace HomeAutomation.Tests.Common.Services;

public class PersonWithSeveralDevicesTests : HaContextTestBase
{
    private readonly InputBooleanEntity _presence;
    private readonly BinarySensorEntity _phone;
    private readonly BinarySensorEntity _watch;
    private readonly List<string> _arrivals = [];
    private readonly List<string> _departures = [];
    private readonly Dictionary<string, DateTime> _changedAt = [];
    private DateTime _startedAt;
    private PersonController? _controller;

    public PersonWithSeveralDevicesTests()
    {
        _presence = new(HaContext, "input_boolean.test_presence");
        _phone = new(HaContext, "binary_sensor.phone");
        _watch = new(HaContext, "binary_sensor.watch");
    }

    [Theory]
    [InlineData("binary_sensor.phone")]
    [InlineData("binary_sensor.watch")]
    public void LeavingWithOneDevice_Should_CountAsLeavingAndArriving(string deviceId)
    {
        StartAtHome();
        var device = new BinarySensorEntity(HaContext, deviceId);

        Disappear(device);
        HaContext.AdvanceTimeBySeconds(30);
        _departures.Should().Equal(deviceId);

        MarkAway();
        HaContext.AdvanceTimeBySeconds(3600);
        Appear(device);
        _arrivals.Should().Equal(deviceId);
    }

    [Fact]
    public void ShortDrop_Should_BeIgnored()
    {
        StartAtHome();

        Disappear(_watch);
        HaContext.AdvanceTimeBySeconds(20);
        Appear(_watch);
        HaContext.AdvanceTimeBySeconds(60);

        _departures.Should().BeEmpty();
        _arrivals.Should().BeEmpty();
    }

    [Theory]
    [InlineData(5)]
    [InlineData(120)]
    public void DeviceLeftAtHome_Should_NotCountAsArriving(int goneInSeconds)
    {
        LeaveWithPhone();
        HaContext.AdvanceTimeBySeconds(3600);

        Disappear(_watch);
        HaContext.AdvanceTimeBySeconds(goneInSeconds);
        Appear(_watch);
        _arrivals.Should().BeEmpty();

        Appear(_phone);
        _arrivals.Should().Equal(_phone.EntityId);
    }

    [Fact]
    public void DeviceLeftAtHome_ShortDropRightAfterLeaving_Should_NotCountAsArriving()
    {
        LeaveWithPhone();

        Disappear(_watch);
        HaContext.AdvanceTimeBySeconds(5);
        Appear(_watch);

        _arrivals.Should().BeEmpty();
    }

    [Fact]
    public void LeavingWithBoth_Should_ArriveWithWhicheverIsSeenFirst()
    {
        LeaveWithPhone();
        Disappear(_watch);
        HaContext.AdvanceTimeBySeconds(3600);

        Appear(_watch);

        _arrivals.Should().Equal(_watch.EntityId);
    }

    [Fact]
    public void MarkedAwayByHand_Should_StillArriveWithTheDeviceThatLeavesLater()
    {
        StartAtHome();
        MarkAway();
        HaContext.AdvanceTimeBySeconds(1800);

        Disappear(_phone);
        HaContext.AdvanceTimeBySeconds(3600);
        Appear(_phone);

        _arrivals.Should().Equal(_phone.EntityId);
    }

    [Fact]
    public void RestartWhileAway_Should_IgnoreDevicesThatReconnectAtOnce()
    {
        Start(presence: "off", phone: "off", watch: "off");

        HaContext.AdvanceTimeBySeconds(10);
        Appear(_watch);
        _arrivals.Should().BeEmpty();

        HaContext.AdvanceTimeBySeconds(3600);
        Appear(_phone);
        _arrivals.Should().Equal(_phone.EntityId);
    }

    [Fact]
    public void RestartWhileAway_Should_IgnoreTheDeviceAlreadyAtHome()
    {
        Start(presence: "off", phone: "off", watch: "on");
        HaContext.AdvanceTimeBySeconds(3600);

        Disappear(_watch);
        HaContext.AdvanceTimeBySeconds(120);
        Appear(_watch);

        _arrivals.Should().BeEmpty();
    }

    [Fact]
    public void DeviceLeftAtHome_Should_CountAgainOnTheNextTrip()
    {
        LeaveWithPhone();
        HaContext.AdvanceTimeBySeconds(3600);
        Appear(_phone);
        _controller!.SetHome();
        HaContext.SetEntityState(_presence.EntityId, "on");
        _arrivals.Clear();

        Disappear(_watch);
        HaContext.AdvanceTimeBySeconds(30);
        MarkAway();
        HaContext.AdvanceTimeBySeconds(3600);
        Appear(_watch);

        _arrivals.Should().Equal(_watch.EntityId);
    }

    private void StartAtHome() => Start(presence: "on", phone: "on", watch: "on");

    private void LeaveWithPhone()
    {
        StartAtHome();
        Disappear(_phone);
        HaContext.AdvanceTimeBySeconds(30);
        MarkAway();
    }

    private void MarkAway()
    {
        _controller!.SetAway();
        HaContext.SetEntityState(_presence.EntityId, "off");
    }

    private void Start(string presence, string phone, string watch)
    {
        _startedAt = SchedulerProvider.Current.Now.UtcDateTime;
        HaContext.SetEntityState(_presence.EntityId, presence);
        HaContext.SetEntityState(_phone.EntityId, phone);
        HaContext.SetEntityState(_watch.EntityId, watch);
        _controller = new PersonController(
            new TrackedPerson
            {
                Name = "Test Person",
                Presence = _presence,
                Counter = new(HaContext, "counter.test"),
                ToggleLocation = new(HaContext, "button.test_toggle"),
                HomeTriggers = [_phone, _watch],
                AwayTriggers = [_phone, _watch],
                MinimumAbsenceSeconds = 30,
                UnlockOnHomeTrigger = true,
            },
            Mock.Of<ILogger<PersonController>>()
        );
        _controller.StartAutomation();
        _controller.OnArrived(new(StartImmediately: false)).Subscribe(_arrivals.Add);
        _controller.OnDeparted(new(StartImmediately: false)).Subscribe(_departures.Add);
    }

    private void Disappear(BinarySensorEntity device) => Change(device, "on", "off");

    private void Appear(BinarySensorEntity device) => Change(device, "off", "on");

    private void Change(BinarySensorEntity device, string from, string to)
    {
        var now = SchedulerProvider.Current.Now.UtcDateTime;
        var since = _changedAt.GetValueOrDefault(device.EntityId, _startedAt);
        _changedAt[device.EntityId] = now;
        HaContext.SetEntityState(device.EntityId, to);
        HaContext.EmitStateChange(
            new StateChange(
                device,
                new EntityState { State = from, LastChanged = since },
                new EntityState { State = to, LastChanged = now }
            )
        );
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _controller?.Dispose();
        }

        base.Dispose(disposing);
    }
}
