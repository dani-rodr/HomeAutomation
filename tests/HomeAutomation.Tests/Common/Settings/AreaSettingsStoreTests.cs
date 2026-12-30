using System.Text.Json.Nodes;
using HomeAutomation.apps.Area.Bathroom.Config;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.Tests.Common.Settings;

public sealed class AreaSettingsStoreTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly AreaSettingsDescriptor _descriptor;
    private readonly AreaSettingsStore _store;
    private readonly Mock<IAreaSettingsChangeNotifier> _changeNotifier;

    public AreaSettingsStoreTests()
    {
        _tempDirectory = Path.Combine(
            Path.GetTempPath(),
            $"area-settings-tests-{Guid.NewGuid():N}"
        );
        Directory.CreateDirectory(_tempDirectory);

        _descriptor = new AreaSettingsDescriptor(
            Key: "bathroom",
            Name: "Bathroom",
            Description: "Bathroom settings",
            SettingsType: typeof(BathroomSettings),
            SettingsFilePath: Path.Combine(_tempDirectory, "bathroom.settings.yaml")
        );

        File.WriteAllText(_descriptor.SettingsFilePath, CreateSettingsYaml());

        var registry = new AreaSettingsRegistry([_descriptor]);
        _changeNotifier = new Mock<IAreaSettingsChangeNotifier>();

        _store = new AreaSettingsStore(
            registry,
            _changeNotifier.Object,
            Mock.Of<ILogger<AreaSettingsStore>>()
        );
    }

    [Fact]
    public void GetSettings_WhenFileExists_ShouldReturnCurrentSettings()
    {
        var settings = _store.GetSettings("bathroom");

        settings["light"]?["motionOnDelaySeconds"]?.GetValue<int>().Should().Be(2);
    }

    [Fact]
    public void SaveSettings_WhenValid_ShouldPersistAndPublish()
    {
        var settings = _store.GetSettings("bathroom");
        settings["light"]!["motionOnDelaySeconds"] = 5;

        var errors = _store.SaveSettings("bathroom", settings);

        errors.Should().BeEmpty();
        _store
            .GetSettings("bathroom")["light"]
            ?["motionOnDelaySeconds"]?.GetValue<int>()
            .Should()
            .Be(5);

        _changeNotifier.Verify(
            x =>
                x.Publish(
                    It.Is<AreaSettingsChangedEvent>(e =>
                        e.AreaKey == "bathroom" && e.ChangeType == AreaSettingsChangeType.Saved
                    )
                ),
            Times.Once
        );
    }

    [Fact]
    public void SaveSettings_ShouldOnlyStoreSettingsThatDifferFromDefaults()
    {
        var settings = _store.GetSettings("bathroom");
        settings["light"]!["motionOnDelaySeconds"] = 7;

        _store.SaveSettings("bathroom", settings);

        File.ReadAllText(_descriptor.SettingsFilePath)
            .Should()
            .Contain("motionOnDelaySeconds: 7")
            .And.NotContain("masterSwitchDisableDelayMinutes");
    }

    [Fact]
    public void SaveSettings_WhenEverythingMatchesDefaults_ShouldRemoveFile()
    {
        var settings = _store.GetSettings("bathroom");
        settings["light"]!["motionOnDelaySeconds"] = DefaultValue("motionOnDelaySeconds");
        settings["light"]!["masterSwitchDisableDelayMinutes"] = DefaultValue(
            "masterSwitchDisableDelayMinutes"
        );

        _store.SaveSettings("bathroom", settings);

        File.Exists(_descriptor.SettingsFilePath).Should().BeFalse();
    }

    [Fact]
    public void SaveSettings_WhenFieldsMissing_ShouldUseTheirDefaults()
    {
        var partial = new JsonObject
        {
            ["light"] = new JsonObject { ["motionOnDelaySeconds"] = 7 },
        };

        _store.SaveSettings("bathroom", partial).Should().BeEmpty();

        _store
            .GetSettings("bathroom")["light"]
            ?["masterSwitchDisableDelayMinutes"]?.GetValue<int>()
            .Should()
            .Be(DefaultValue("masterSwitchDisableDelayMinutes"));
    }

    [Fact]
    public void SaveSettings_WhenInvalid_ShouldReturnErrorsAndNotPublish()
    {
        var settings = _store.GetSettings("bathroom");
        settings["light"]!["motionOnDelaySeconds"] = 99;

        var errors = _store.SaveSettings("bathroom", settings);

        errors.Should().ContainKey("light.motionOnDelaySeconds");

        _changeNotifier.Verify(x => x.Publish(It.IsAny<AreaSettingsChangedEvent>()), Times.Never);
    }

    [Fact]
    public void SaveSettings_WhenPayloadMalformed_ShouldReturnSettingsError()
    {
        var malformed = new JsonObject { ["light"] = "not-an-object" };

        var errors = _store.SaveSettings("bathroom", malformed);

        errors.Should().ContainKey("settings");
    }

    [Fact]
    public void ResetSettings_ShouldRestoreDefaultsAndPublish()
    {
        File.WriteAllText(
            _descriptor.SettingsFilePath,
            $"""
            {typeof(BathroomSettings).FullName}:
              light:
                motionOnDelaySeconds: 9
                masterSwitchDisableDelayMinutes: 10
            """
        );

        var store = CreateStore();

        var settings = store.GetSettings("bathroom");
        settings["light"]!["motionOnDelaySeconds"] = 6;
        store.SaveSettings("bathroom", settings);

        var reset = store.ResetSettings("bathroom");

        reset["light"]
            ?["motionOnDelaySeconds"]?.GetValue<int>()
            .Should()
            .Be(DefaultValue("motionOnDelaySeconds"));
        store
            .GetSettings("bathroom")["light"]
            ?["motionOnDelaySeconds"]?.GetValue<int>()
            .Should()
            .Be(DefaultValue("motionOnDelaySeconds"));
        File.Exists(_descriptor.SettingsFilePath).Should().BeFalse();

        _changeNotifier.Verify(
            x =>
                x.Publish(
                    It.Is<AreaSettingsChangedEvent>(e =>
                        e.AreaKey == "bathroom" && e.ChangeType == AreaSettingsChangeType.Reset
                    )
                ),
            Times.Once
        );
    }

    [Fact]
    public void GetSettings_WhenYamlMissingFields_ShouldFillFromDefaults()
    {
        File.WriteAllText(
            _descriptor.SettingsFilePath,
            $"""
            {typeof(BathroomSettings).FullName}:
              light:
                motionOnDelaySeconds: 4
            """
        );

        var settings = CreateStore().GetSettings("bathroom");

        settings["light"]?["motionOnDelaySeconds"]?.GetValue<int>().Should().Be(4);
        settings["light"]
            ?["masterSwitchDisableDelayMinutes"]?.GetValue<int>()
            .Should()
            .Be(DefaultValue("masterSwitchDisableDelayMinutes"));
    }

    [Fact]
    public void GetSettings_WhenYamlMissing_ShouldUseDefaultsWithoutCreatingFile()
    {
        File.Delete(_descriptor.SettingsFilePath);

        var store = CreateStore();

        var settings = store.GetSettings("bathroom");

        File.Exists(_descriptor.SettingsFilePath).Should().BeFalse();
        settings["light"]
            ?["motionOnDelaySeconds"]?.GetValue<int>()
            .Should()
            .Be(DefaultValue("motionOnDelaySeconds"));
        settings["light"]
            ?["masterSwitchDisableDelayMinutes"]?.GetValue<int>()
            .Should()
            .Be(DefaultValue("masterSwitchDisableDelayMinutes"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private static int DefaultValue(string setting)
    {
        using var stream = typeof(BathroomSettings).Assembly.GetManifestResourceStream(
            "bathroom.settings.yaml"
        )!;
        using var reader = new StreamReader(stream);
        var line = reader.ReadToEnd().Split('\n').Single(x => x.Contains($"{setting}:"));

        return int.Parse(line.Split(':')[1]);
    }

    private static string CreateSettingsYaml() =>
        $"""
            {typeof(BathroomSettings).FullName}:
              light:
                motionOnDelaySeconds: 2
                masterSwitchDisableDelayMinutes: 5
            """;

    private AreaSettingsStore CreateStore() =>
        new(
            new AreaSettingsRegistry([_descriptor]),
            _changeNotifier.Object,
            Mock.Of<ILogger<AreaSettingsStore>>()
        );
}
