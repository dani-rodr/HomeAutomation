using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace HomeAutomation.apps.Common.Settings;

public sealed class AreaSettingsStore(
    AreaSettingsRegistry registry,
    IAreaSettingsChangeNotifier changeNotifier,
    ILogger<AreaSettingsStore> logger
) : IAreaSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private static readonly IDeserializer YamlDeserializer = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .WithAttemptingUnquotedStringTypeDeserialization()
        .Build();

    private static readonly ISerializer YamlSerializer = new SerializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .Build();

    public IReadOnlyCollection<AreaSettingsDescriptor> ListAreas() => registry.List();

    public JsonObject GetSettings(string areaKey)
    {
        var descriptor = ResolveDescriptor(areaKey);
        return SerializeToJsonObject(GetSettingsObject(descriptor));
    }

    public T GetSettings<T>(string areaKey)
        where T : class
    {
        return (T)GetSettings(areaKey, typeof(T));
    }

    public object GetSettings(string areaKey, Type settingsType)
    {
        ArgumentNullException.ThrowIfNull(settingsType);
        var descriptor = ResolveDescriptor(areaKey);

        if (descriptor.SettingsType != settingsType)
        {
            throw new InvalidOperationException(
                $"Area '{areaKey}' requires settings type '{descriptor.SettingsType.Name}', but '{settingsType.Name}' was requested."
            );
        }

        return GetSettingsObject(descriptor);
    }

    public IReadOnlyDictionary<string, string[]> SaveSettings(string areaKey, JsonObject settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var descriptor = ResolveDescriptor(areaKey);

        var defaults = LoadDefaults(descriptor);
        object typed;
        try
        {
            typed = DeserializeToType(
                Merge(defaults.DeepClone().AsObject(), settings),
                descriptor.SettingsType
            );
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to deserialize settings for area '{AreaKey}'.", areaKey);
            return new Dictionary<string, string[]>
            {
                ["settings"] = ["Settings format is invalid for this area."],
            };
        }

        var errors = AreaSettingsValidator.Validate(typed);
        if (errors.Count > 0)
        {
            return errors;
        }

        SaveOverrides(descriptor, defaults, typed);

        changeNotifier.Publish(
            new AreaSettingsChangedEvent(
                areaKey,
                AreaSettingsChangeType.Saved,
                DateTimeOffset.UtcNow
            )
        );

        return EmptyValidationErrors;
    }

    public JsonObject ResetSettings(string areaKey)
    {
        var descriptor = ResolveDescriptor(areaKey);
        DeleteFile(descriptor);

        changeNotifier.Publish(
            new AreaSettingsChangedEvent(
                areaKey,
                AreaSettingsChangeType.Reset,
                DateTimeOffset.UtcNow
            )
        );

        return GetSettings(areaKey);
    }

    private object GetSettingsObject(AreaSettingsDescriptor descriptor)
    {
        var settings = LoadDefaults(descriptor);

        // The file only holds the settings that differ from the defaults
        if (File.Exists(descriptor.SettingsFilePath))
        {
            settings = Merge(settings, LoadSectionFromFile(descriptor));
        }

        return DeserializeToType(settings, descriptor.SettingsType);
    }

    private static void SaveOverrides(
        AreaSettingsDescriptor descriptor,
        JsonObject defaults,
        object settings
    )
    {
        var overrides = GetOverrides(
            SerializeToJsonObject(DeserializeToType(defaults, descriptor.SettingsType)),
            SerializeToJsonObject(settings)
        );

        if (overrides.Count == 0)
        {
            DeleteFile(descriptor);
            return;
        }

        SaveSectionToFile(descriptor, overrides);
    }

    private static JsonObject GetOverrides(JsonObject defaults, JsonObject settings)
    {
        var overrides = new JsonObject();
        foreach (var (key, value) in settings)
        {
            if (JsonNode.DeepEquals(defaults[key], value))
            {
                continue;
            }

            overrides[key] =
                defaults[key] is JsonObject section && value is JsonObject sectionSettings
                    ? GetOverrides(section, sectionSettings)
                    : value?.DeepClone();
        }

        return overrides;
    }

    private AreaSettingsDescriptor ResolveDescriptor(string areaKey)
    {
        if (!registry.TryGet(areaKey, out var descriptor))
        {
            throw new KeyNotFoundException($"Unknown area '{areaKey}'.");
        }

        return descriptor;
    }

    private static JsonObject LoadSectionFromFile(AreaSettingsDescriptor descriptor)
    {
        return ParseSection(
            File.ReadAllText(descriptor.SettingsFilePath),
            descriptor,
            descriptor.SettingsFilePath
        );
    }

    private static JsonObject LoadDefaults(AreaSettingsDescriptor descriptor)
    {
        var resourceName = $"{descriptor.Key}.settings.yaml";
        using var stream =
            descriptor.SettingsType.Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Default settings '{resourceName}' are not embedded in the app."
            );
        using var reader = new StreamReader(stream);

        return ParseSection(reader.ReadToEnd(), descriptor, resourceName);
    }

    private static JsonObject Merge(JsonObject defaults, JsonObject overrides)
    {
        foreach (var (key, value) in overrides)
        {
            defaults[key] =
                defaults[key] is JsonObject section && value is JsonObject sectionOverrides
                    ? Merge(section.DeepClone().AsObject(), sectionOverrides)
                    : value?.DeepClone();
        }

        return defaults;
    }

    private static JsonObject ParseSection(
        string yaml,
        AreaSettingsDescriptor descriptor,
        string source
    )
    {
        var root = ParseYamlAsJsonObject(yaml, source);
        if (
            root[descriptor.SettingsSectionKey] is not JsonObject section
            && root[ToCamelCase(descriptor.SettingsSectionKey)] is not JsonObject
        )
        {
            throw new InvalidOperationException(
                $"Settings file '{source}' does not contain section '{descriptor.SettingsSectionKey}'."
            );
        }

        section =
            root[descriptor.SettingsSectionKey] as JsonObject
            ?? (root[ToCamelCase(descriptor.SettingsSectionKey)] as JsonObject)!;

        return section.DeepClone().AsObject();
    }

    private static void DeleteFile(AreaSettingsDescriptor descriptor)
    {
        if (File.Exists(descriptor.SettingsFilePath))
        {
            File.Delete(descriptor.SettingsFilePath);
        }
    }

    private static void SaveSectionToFile(AreaSettingsDescriptor descriptor, JsonObject settings)
    {
        var root = new JsonObject { [descriptor.SettingsSectionKey] = settings.DeepClone() };

        var yaml = YamlSerializer.Serialize(ToPlainObject(root));
        SaveAtomically(descriptor.SettingsFilePath, yaml);
    }

    private static JsonObject ParseYamlAsJsonObject(string yaml, string source)
    {
        var raw = YamlDeserializer.Deserialize<object?>(yaml);
        var node = ToJsonNode(raw);
        return node as JsonObject
            ?? throw new InvalidOperationException(
                $"Settings YAML '{source}' must contain an object."
            );
    }

    private static object DeserializeToType(JsonObject settings, Type settingsType)
    {
        var typed = settings.Deserialize(settingsType, JsonOptions);
        return typed
            ?? throw new InvalidOperationException(
                $"Unable to deserialize settings to '{settingsType.Name}'."
            );
    }

    private static JsonObject SerializeToJsonObject(object settings)
    {
        var node = JsonSerializer.SerializeToNode(settings, settings.GetType(), JsonOptions);
        return node as JsonObject
            ?? throw new InvalidOperationException(
                $"Unable to serialize settings '{settings.GetType().Name}' to a JSON object."
            );
    }

    private static void SaveAtomically(string filePath, string content)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new InvalidOperationException($"Cannot resolve directory for '{filePath}'.");
        }

        Directory.CreateDirectory(directory);

        var tempPath = Path.Combine(
            directory,
            $".{Path.GetFileName(filePath)}.{Guid.NewGuid():N}.tmp"
        );
        File.WriteAllText(tempPath, content);

        if (File.Exists(filePath))
        {
            File.Replace(
                tempPath,
                filePath,
                destinationBackupFileName: null,
                ignoreMetadataErrors: true
            );
            return;
        }

        File.Move(tempPath, filePath);
    }

    private static JsonNode? ToJsonNode(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value is IDictionary<object, object> objectDictionary)
        {
            var obj = new JsonObject();
            foreach (var entry in objectDictionary)
            {
                var key = entry.Key?.ToString();
                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                obj[key] = ToJsonNode(entry.Value);
            }

            return obj;
        }

        if (value is IDictionary<string, object> stringDictionary)
        {
            var obj = new JsonObject();
            foreach (var entry in stringDictionary)
            {
                obj[entry.Key] = ToJsonNode(entry.Value);
            }

            return obj;
        }

        if (value is IEnumerable<object> listValue && value is not string)
        {
            var array = new JsonArray();
            foreach (var item in listValue)
            {
                array.Add(ToJsonNode(item));
            }

            return array;
        }

        return JsonSerializer.SerializeToNode(value, JsonOptions);
    }

    private static object? ToPlainObject(JsonNode? node)
    {
        return node switch
        {
            null => null,
            JsonValue value => ToPlainScalar(value),
            JsonArray array => array.Select(ToPlainObject).ToList(),
            JsonObject obj => obj.ToDictionary(x => x.Key, x => ToPlainObject(x.Value)),
            _ => null,
        };
    }

    private static object? ToPlainScalar(JsonValue value)
    {
        if (value.TryGetValue<bool>(out var asBool))
        {
            return asBool;
        }

        if (value.TryGetValue<int>(out var asInt))
        {
            return asInt;
        }

        if (value.TryGetValue<long>(out var asLong))
        {
            return asLong;
        }

        if (value.TryGetValue<double>(out var asDouble))
        {
            return asDouble;
        }

        if (value.TryGetValue<decimal>(out var asDecimal))
        {
            return asDecimal;
        }

        if (value.TryGetValue<string>(out var asString))
        {
            return asString;
        }

        return value.ToString();
    }

    private static string ToCamelCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        return char.ToLowerInvariant(value[0]) + value[1..];
    }

    private static readonly IReadOnlyDictionary<string, string[]> EmptyValidationErrors =
        new Dictionary<string, string[]>();
}
