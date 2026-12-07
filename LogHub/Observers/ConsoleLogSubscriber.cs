using LogHub.Abstractions;

namespace LogHub.Observers;

public sealed class ConsoleLogSubscriber(ILogWriter writer) : ILogPipelineObserver
{
    public void OnRecord(LogPipelineEvent notification) => writer.Write(notification.FormattedMessage);

    public void OnRecordAvailable(ILogPipelineEventSource source)
    {
        if (source.CurrentEvent is { } notification)
            writer.Write(notification.FormattedMessage);
    }
}
