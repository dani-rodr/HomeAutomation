using System.Reflection;
using HomeAutomation.apps.Common.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using YamlDotNet.Serialization;

namespace HomeAutomation.Tests.Common.Settings;

/// <summary>
/// The YAML files are the only source of default settings, so each must be complete and valid.
/// </summary>
public class AreaSettingsDefaultsTests
{
    private static readonly AreaSettingsRegistry Registry = AreaSettingsRegistry.CreateFromAssembly(
        typeof(AreaSettingsRegistry).Assembly
    );

    public static TheoryData<string> AreaKeys => [.. Registry.List().Select(area => area.Key)];

    [Theory]
    [MemberData(nameof(AreaKeys))]
    public void Yaml_Should_DefineEverySetting(string areaKey)
    {
        var area = GetArea(areaKey);

        var defined = new HashSet<string>();
        CollectKeys(ReadDefaults(area), "", defined);

        defined.Should().BeEquivalentTo(GetSettingNames(area.SettingsType, ""));
    }

    [Theory]
    [MemberData(nameof(AreaKeys))]
    public void MissingSettingsFile_Should_UseValidDefaultsFromYaml(string areaKey)
    {
        var directory = Directory.CreateTempSubdirectory("area-settings-defaults-");
        try
        {
            var area = GetArea(areaKey) with
            {
                SettingsFilePath = Path.Combine(directory.FullName, "missing.settings.yaml"),
            };
            using var notifier = new AreaSettingsChangeNotifier();
            var store = new AreaSettingsStore(
                new AreaSettingsRegistry([area]),
                notifier,
                NullLogger<AreaSettingsStore>.Instance
            );

            var settings = store.GetSettings(areaKey, area.SettingsType);

            AreaSettingsValidator.Validate(settings).Should().BeEmpty();

            store.SaveSettings(areaKey, store.GetSettings(areaKey)).Should().BeEmpty();
            File.Exists(area.SettingsFilePath)
                .Should()
                .BeFalse("saving unchanged defaults must not store anything");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("kitchen", "apps/Area/Kitchen/Config/kitchen.settings.yaml")]
    [InlineData("security", "apps/Security/Config/security.settings.yaml")]
    public void SettingsFile_Should_BeInTheFolderOfItsSettings(string areaKey, string expected) =>
        Path.GetRelativePath(AppContext.BaseDirectory, GetArea(areaKey).SettingsFilePath)
            .Replace('\\', '/')
            .Should()
            .Be(expected);

    private static AreaSettingsDescriptor GetArea(string areaKey)
    {
        Registry.TryGet(areaKey, out var area).Should().BeTrue();
        return area;
    }

    private static object ReadDefaults(AreaSettingsDescriptor area)
    {
        using var stream = area.SettingsType.Assembly.GetManifestResourceStream(
            $"{area.Key}.settings.yaml"
        )!;
        using var reader = new StreamReader(stream);
        var root = new Deserializer().Deserialize<Dictionary<string, object>>(reader);

        return root[area.SettingsSectionKey];
    }

    private static void CollectKeys(object node, string path, HashSet<string> keys)
    {
        if (node is not IDictionary<object, object> section)
        {
            keys.Add(path);
            return;
        }

        foreach (var (key, value) in section)
        {
            CollectKeys(value, $"{path}/{key}", keys);
        }
    }

    private static IEnumerable<string> GetSettingNames(Type type, string path) =>
        type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .SelectMany(property =>
            {
                var name = $"{path}/{char.ToLowerInvariant(property.Name[0])}{property.Name[1..]}";
                return property.PropertyType.IsPrimitive || property.PropertyType == typeof(string)
                    ? [name]
                    : GetSettingNames(property.PropertyType, name);
            });
}
