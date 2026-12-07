using System.Reflection;
using LogHub.Abstractions;

namespace LogHub.Writers;

public static class WriterCatalog
{
    public static ILogWriter Create(string name, Assembly assembly)
    {
        var type = assembly.GetTypes().SingleOrDefault(candidate =>
            candidate.IsClass && !candidate.IsAbstract &&
            typeof(ILogWriter).IsAssignableFrom(candidate) &&
            string.Equals(candidate.GetCustomAttribute<LogSinkAttribute>()?.Name,
                name, StringComparison.OrdinalIgnoreCase));

        if (type is null)
            throw new ArgumentException($"Неизвестный приёмник «{name}».");

        return (ILogWriter)Activator.CreateInstance(type)!;
    }
}
