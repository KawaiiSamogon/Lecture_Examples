using LogHub;

namespace LogHub.Filters;

public sealed class MinimumLogLevelFilter(LogLevel minimumLevel) : LogFilterHandler
{
    protected override bool Matches(LogEntry entry) => entry.Level >= minimumLevel;
}
