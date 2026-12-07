namespace LogHub.Abstractions;

public interface ILogFormatter
{
    string Format(LogEntry entry);
}
