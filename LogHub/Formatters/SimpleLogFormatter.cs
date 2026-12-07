using LogHub.Abstractions;

namespace LogHub.Formatters;

public class SimpleLogFormatter : ILogFormatter
{
    public string Format(LogEntry entry)
    {
        return $"[{DateTime.Now}] User: {entry.User}, Action: {entry.Action}, Object: {entry.Object}, Details: {entry.Details}";
    }
}
