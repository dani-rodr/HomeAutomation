using System.Reactive.Disposables;
using HomeAutomation.apps.Common.Settings;

namespace HomeAutomation.apps.Common.Base;

[NetDaemonApp]
public abstract class AppBase<TSettings> : IDisposable
    where TSettings : class, new()
{
    private readonly IAppConfig<TSettings> _appConfig;
    private readonly List<IAutomation> _automations = [];
    private readonly SerialDisposable _settingsChange = new();

    protected AppBase(IAppConfig<TSettings> appConfig)
    {
        ArgumentNullException.ThrowIfNull(appConfig);
        ArgumentNullException.ThrowIfNull(appConfig.Value);

        _appConfig = appConfig;

        StartAutomations();
        RestartOnSettingsChange();
    }

    protected TSettings Settings => _appConfig.Value;

    protected abstract IEnumerable<IAutomation> CreateAutomations();

    public virtual void Dispose()
    {
        _settingsChange.Dispose();
        StopAutomations(_automations);
        _automations.Clear();
        GC.SuppressFinalize(this);
    }

    private void StartAutomations()
    {
        _automations.AddRange(CreateAutomations());

        var startedAutomations = new List<IAutomation>();

        try
        {
            foreach (var automation in _automations)
            {
                startedAutomations.Add(automation);
                automation.StartAutomation();
            }
        }
        catch
        {
            StopAutomations(startedAutomations);
            _automations.Clear();
            throw;
        }
    }

    private static void StopAutomations(IEnumerable<IAutomation> automations)
    {
        foreach (var automation in automations)
        {
            automation.Dispose();
        }
    }

    // Subscribes again after each restart, so the automations always handle a change first
    private void RestartOnSettingsChange()
    {
        if (_appConfig is ILiveAppConfig<TSettings> liveConfig)
        {
            _settingsChange.Disposable = liveConfig.Changes.Take(1).Subscribe(_ => Restart());
        }
    }

    private void Restart()
    {
        StopAutomations(_automations);
        _automations.Clear();

        try
        {
            StartAutomations();
        }
        finally
        {
            // Also after a failure, so saving corrected settings starts the app again
            RestartOnSettingsChange();
        }
    }
}
