using LogHub;

namespace LogHub.Filters;

public interface ILogFilterHandler
{
    ILogFilterHandler? Next { get; }
    void SetNext(ILogFilterHandler? next);
    bool Handle(LogEntry entry);
}
