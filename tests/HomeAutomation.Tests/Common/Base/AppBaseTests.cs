using System.Reactive.Subjects;
using HomeAutomation.apps.Common.Base;
using HomeAutomation.apps.Common.Interface;
using HomeAutomation.apps.Common.Settings;
using NetDaemon.AppModel;

namespace HomeAutomation.Tests.Common.Base;

public class AppBaseTests
{
    [Fact]
    public void Constructor_WhenStartAutomationFailsMidSequence_ShouldDisposePreviouslyStartedAutomations()
    {
        // Arrange
        var first = new Mock<IAutomation>();
        var second = new Mock<IAutomation>();
        var third = new Mock<IAutomation>();

        second
            .Setup(x => x.StartAutomation())
            .Throws(new InvalidOperationException("start failed"));

        // Act
        var act = () =>
            _ = new TestApp(
                new TestAppConfig<NoAppSettings>(new()),
                [first.Object, second.Object, third.Object]
            );

        // Assert
        act.Should().Throw<InvalidOperationException>();
        first.Verify(x => x.StartAutomation(), Times.Once);
        second.Verify(x => x.StartAutomation(), Times.Once);
        third.Verify(x => x.StartAutomation(), Times.Never);
        first.Verify(x => x.Dispose(), Times.Once);
        second.Verify(x => x.Dispose(), Times.Once);
        third.Verify(x => x.Dispose(), Times.Never);
    }

    [Fact]
    public void Dispose_WhenAllAutomationsStarted_ShouldDisposeAll()
    {
        // Arrange
        var first = new Mock<IAutomation>();
        var second = new Mock<IAutomation>();
        var app = new TestApp(
            new TestAppConfig<NoAppSettings>(new()),
            [first.Object, second.Object]
        );

        // Act
        app.Dispose();

        // Assert
        first.Verify(x => x.StartAutomation(), Times.Once);
        second.Verify(x => x.StartAutomation(), Times.Once);
        first.Verify(x => x.Dispose(), Times.Once);
        second.Verify(x => x.Dispose(), Times.Once);
    }

    [Fact]
    public void SettingsChange_ShouldRestartAutomationsWithNewSettings()
    {
        var config = new TestLiveConfig { Value = new() { Delay = 1 } };
        using var app = new LiveTestApp(config);

        config.Change(new() { Delay = 2 });
        config.Change(new() { Delay = 3 });

        app.Created.Select(x => x.Delay).Should().Equal(1, 2, 3);
        app.Created[0].Automation.Verify(x => x.Dispose(), Times.Once);
        app.Created[1].Automation.Verify(x => x.Dispose(), Times.Once);
        app.Created[2].Automation.Verify(x => x.StartAutomation(), Times.Once);
        app.Created[2].Automation.Verify(x => x.Dispose(), Times.Never);
    }

    [Fact]
    public void SettingsChange_AfterFailedRestart_ShouldStartAgain()
    {
        var config = new TestLiveConfig { Value = new() { Delay = 1 } };
        using var app = new LiveTestApp(config);

        var saveInvalid = () => config.Change(new() { Delay = LiveTestApp.InvalidDelay });
        saveInvalid.Should().Throw<InvalidOperationException>();
        config.Change(new() { Delay = 3 });

        app.Created[^1].Delay.Should().Be(3);
        app.Created[^1].Automation.Verify(x => x.StartAutomation(), Times.Once);
    }

    [Fact]
    public void SettingsChange_AfterDispose_ShouldNotRestart()
    {
        var config = new TestLiveConfig();
        var app = new LiveTestApp(config);

        app.Dispose();
        config.Change(new());

        app.Created.Should().ContainSingle();
    }

    public sealed class LiveSettings
    {
        public int Delay { get; init; }
    }

    private sealed class LiveTestApp(ILiveAppConfig<LiveSettings> config)
        : AppBase<LiveSettings>(config)
    {
        public const int InvalidDelay = -1;

        public List<(int Delay, Mock<IAutomation> Automation)> Created { get; } = [];

        protected override IEnumerable<IAutomation> CreateAutomations()
        {
            var automation = new Mock<IAutomation>();
            if (Settings.Delay == InvalidDelay)
            {
                automation.Setup(x => x.StartAutomation()).Throws<InvalidOperationException>();
            }

            Created.Add((Settings.Delay, automation));
            yield return automation.Object;
        }
    }

    private sealed class TestLiveConfig : ILiveAppConfig<LiveSettings>
    {
        private readonly Subject<LiveSettings> _changes = new();

        public LiveSettings Value { get; set; } = new();
        public LiveSettings Settings => Value;
        public IObservable<LiveSettings> Changes => _changes;

        public void Change(LiveSettings settings)
        {
            Value = settings;
            _changes.OnNext(settings);
        }
    }

    private sealed class TestApp(
        IAppConfig<NoAppSettings> appConfig,
        IReadOnlyList<IAutomation> automations
    ) : AppBase<NoAppSettings>(appConfig)
    {
        protected override IEnumerable<IAutomation> CreateAutomations() => automations;
    }

    private sealed class TestAppConfig<T>(T value) : IAppConfig<T>
        where T : class, new()
    {
        public T Value { get; } = value;
    }
}
