using LogHub;

namespace LogHub.Filters;

public abstract class LogFilterHandler : ILogFilterHandler
{
    public ILogFilterHandler? Next { get; private set; }

    public void SetNext(ILogFilterHandler? next) => Next = next;

    public bool Handle(LogEntry entry) => Matches(entry) && (Next?.Handle(entry) ?? true);

    protected abstract bool Matches(LogEntry entry);
}
