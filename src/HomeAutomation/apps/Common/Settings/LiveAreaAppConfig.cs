using System.Reactive.Subjects;

namespace HomeAutomation.apps.Common.Settings;

public sealed class LiveAreaAppConfig<T> : ILiveAppConfig<T>, IDisposable
    where T : class, new()
{
    private readonly IAreaSettingsStore _areaSettingsStore;
    private readonly ILogger<LiveAreaAppConfig<T>> _logger;
    private readonly string _areaKey;
    private readonly Subject<T> _changes = new();
    private readonly IDisposable _subscription;
    private T _value;

    public LiveAreaAppConfig(
        IAreaSettingsStore areaSettingsStore,
        IAreaSettingsChangeNotifier areaSettingsChangeNotifier,
        AreaSettingsRegistry registry,
        ILogger<LiveAreaAppConfig<T>> logger
    )
    {
        if (!registry.TryGetBySettingsType(typeof(T), out var descriptor))
        {
            throw new InvalidOperationException(
                $"'{typeof(T).Name}' is not an area settings type."
            );
        }

        _areaSettingsStore = areaSettingsStore;
        _logger = logger;
        _areaKey = descriptor.Key;
        _value = _areaSettingsStore.GetSettings<T>(_areaKey);
        _subscription = areaSettingsChangeNotifier
            .Changes.Where(change =>
                string.Equals(change.AreaKey, _areaKey, StringComparison.OrdinalIgnoreCase)
            )
            .Subscribe(_ => ReloadFromStore());
    }

    public T Value => _value;

    public T Settings => _value;

    public IObservable<T> Changes => _changes;

    public void Dispose()
    {
        _subscription.Dispose();
        _changes.Dispose();
    }

    private void ReloadFromStore()
    {
        _value = _areaSettingsStore.GetSettings<T>(_areaKey);

        _logger.LogInformation(
            "Reloaded live settings for area '{AreaKey}' and type '{SettingsTypeName}'.",
            _areaKey,
            typeof(T).Name
        );

        try
        {
            _changes.OnNext(_value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to apply new settings for area '{AreaKey}'.", _areaKey);
        }
    }
}
