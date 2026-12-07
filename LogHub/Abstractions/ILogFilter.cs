namespace LogHub.Abstractions;

public interface ILogFilter
{
    bool IsValid(LogEntry entry);
}
