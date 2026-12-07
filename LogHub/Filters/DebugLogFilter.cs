using LogHub.Abstractions;

namespace LogHub.Filters;

public class DebugLogFilter : ILogFilter
{
    public bool IsValid(LogEntry entry)
    {
        // Пропускаем все, кроме DEBUG
        return entry.Action != "DEBUG";
    }
}
