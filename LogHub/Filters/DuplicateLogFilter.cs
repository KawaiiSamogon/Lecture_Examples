using LogHub;

namespace LogHub.Filters;

public sealed class DuplicateLogFilter : LogFilterHandler
{
    private readonly HashSet<LogIdentity> _seen = [];

    protected override bool Matches(LogEntry entry) => _seen.Add(
        new LogIdentity(entry.User, entry.Action, entry.Object, entry.Details));

    private readonly record struct LogIdentity(
        string User,
        string Action,
        string Object,
        string Details);
}
