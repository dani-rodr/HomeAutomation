using System.Linq;

namespace HomeAutomation.apps.Common.Services;

/// <summary>
/// Remembers which of a person's devices stayed home when they left, so that one dropping and
/// coming back isn't taken for the person arriving.
/// </summary>
public class LeftBehindDevices(IReadOnlyList<BinarySensorEntity> devices)
{
    // Devices leaving together don't disappear at the same moment
    private static readonly TimeSpan LeaveTogether = TimeSpan.FromMinutes(5);

    // After a restart every device reconnects at once, including those left at home
    private static readonly TimeSpan Startup = TimeSpan.FromMinutes(1);

    private readonly Lock _lock = new();
    private readonly HashSet<string> _leftBehind = [];
    private DateTimeOffset _startedAt = DateTimeOffset.MinValue;
    private DateTimeOffset _leftAt = DateTimeOffset.MinValue;

    private static DateTimeOffset Now => SchedulerProvider.Current.Now;

    public void Start(bool isAway)
    {
        lock (_lock)
        {
            _startedAt = Now;
            if (isAway)
            {
                AddPresentDevices();
            }
        }
    }

    public void PersonLeft()
    {
        lock (_lock)
        {
            _leftAt = Now;
            _leftBehind.Clear();
            AddPresentDevices();
        }
    }

    public void PersonArrived()
    {
        lock (_lock)
        {
            _leftBehind.Clear();
        }
    }

    public void DeviceLeft(string entityId)
    {
        lock (_lock)
        {
            // Nothing has left yet when the person was marked away by hand
            if (_leftBehind.Count == devices.Count)
            {
                _leftAt = Now;
            }

            if (Now - _leftAt <= LeaveTogether)
            {
                _leftBehind.Remove(entityId);
            }
        }
    }

    /// <summary>Whether this device coming into range means the person is back.</summary>
    public bool IsArrival(string entityId)
    {
        lock (_lock)
        {
            if (Now - _startedAt < Startup)
            {
                _leftBehind.Add(entityId);
            }

            return !_leftBehind.Contains(entityId);
        }
    }

    private void AddPresentDevices() =>
        _leftBehind.UnionWith(devices.Where(d => d.IsOn()).Select(d => d.EntityId));
}
