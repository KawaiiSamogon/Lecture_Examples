using LogHub;

namespace LogHub.Observers;

public sealed record LogPipelineEvent(long Sequence, LogEntry Entry, string FormattedMessage);
