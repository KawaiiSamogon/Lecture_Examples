using System.Collections.Concurrent;
using LogHub.Abstractions;

namespace LogHub.Configuration;

public sealed class ClassicConfigService : IConfigService
{
    private static readonly object InstanceLock = new();
    private static ClassicConfigService? _instance;
    private readonly ConcurrentDictionary<string, string> _values = new();

    private ClassicConfigService()
    {
    }

    public static ClassicConfigService Instance()
    {
        lock (InstanceLock)
        {
            return _instance ??= new ClassicConfigService();
        }
    }

    public string? GetValue(string key) => _values.GetValueOrDefault(key);

    public void SetValue(string key, string value) => _values[key] = value;
}
