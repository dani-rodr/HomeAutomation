using System.Text.Json;
using HomeAutomation.apps.Common.Settings;
using Microsoft.Extensions.Logging.Abstractions;

namespace HomeAutomation.Tests.Common.Settings;

/// <summary>
/// The code defaults are used when a settings file is missing, such as on a new add-on version.
/// They must match the YAML files in the repository.
/// </summary>
public class AreaSettingsDefaultsTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private static readonly AreaSettingsRegistry Registry = AreaSettingsRegistry.CreateFromAssembly(
        typeof(AreaSettingsRegistry).Assembly
    );

    public static TheoryData<string> AreaKeys => [.. Registry.List().Select(area => area.Key)];

    [Theory]
    [MemberData(nameof(AreaKeys))]
    public void CodeDefaults_Should_MatchRepositoryYaml(string areaKey)
    {
        Registry.TryGet(areaKey, out var area).Should().BeTrue();
        File.Exists(area.SettingsFilePath).Should().BeTrue();

        using var notifier = new AreaSettingsChangeNotifier();
        var store = new AreaSettingsStore(
            Registry,
            notifier,
            NullLogger<AreaSettingsStore>.Instance
        );

        var yaml = store.GetSettings(areaKey, area.SettingsType);
        var defaults = Activator.CreateInstance(area.SettingsType)!;

        ToJson(defaults).Should().Be(ToJson(yaml));
    }

    [Theory]
    [MemberData(nameof(AreaKeys))]
    public void CodeDefaults_Should_BeValid(string areaKey)
    {
        Registry.TryGet(areaKey, out var area).Should().BeTrue();

        AreaSettingsValidator
            .Validate(Activator.CreateInstance(area.SettingsType)!)
            .Should()
            .BeEmpty();
    }

    private static string ToJson(object settings) =>
        JsonSerializer.Serialize(settings, settings.GetType(), JsonOptions);
}
