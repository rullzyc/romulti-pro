using RoMultiPro.Models;

namespace RoMultiPro.Services;

public sealed class LoggerService
{
    private readonly List<ActivityLogEntry> _logs = new();
    private readonly object _lock = new();
    public event Action<ActivityLogEntry>? OnLog;

    public ActivityLogEntry Log(string level, string category, string message)
    {
        var entry = new ActivityLogEntry
        {
            Id = Guid.NewGuid().ToString("N")[..12],
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            Level = level,
            Category = category,
            Message = message
        };
        lock (_lock)
        {
            _logs.Insert(0, entry);
            if (_logs.Count > 300) _logs.RemoveRange(300, _logs.Count - 300);
        }
        OnLog?.Invoke(entry);
        return entry;
    }

    public List<ActivityLogEntry> GetAll()
    {
        lock (_lock) return new List<ActivityLogEntry>(_logs);
    }

    public void Clear()
    {
        lock (_lock) _logs.Clear();
    }
}
