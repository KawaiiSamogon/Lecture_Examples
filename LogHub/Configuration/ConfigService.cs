using System.Collections.Concurrent;
using LogHub.Abstractions;

namespace LogHub.Configuration;

public sealed class ConfigService(IEnumerable<KeyValuePair<string, string>> initialValues) : IConfigService
{
    private readonly ConcurrentDictionary<string, string> _values = new(initialValues);

    public string? GetValue(string key) => _values.GetValueOrDefault(key);

    public void SetValue(string key, string value) => _values[key] = value;
}
