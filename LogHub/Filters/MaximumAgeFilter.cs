using LogHub;

namespace LogHub.Filters;

public sealed class MaximumAgeFilter(TimeSpan maximumAge) : LogFilterHandler
{
    protected override bool Matches(LogEntry entry) => entry.Timestamp >= DateTimeOffset.UtcNow - maximumAge;
}
