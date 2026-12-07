namespace LogHub.Observers;

public sealed class CriticalLogAlertSubscriber : ILogPipelineObserver
{
    private readonly List<LogPipelineEvent> _alerts = [];
    public IReadOnlyList<LogPipelineEvent> Alerts => _alerts.AsReadOnly();

    public void OnRecord(LogPipelineEvent notification)
    {
        if (notification.Entry.Level == LogLevel.Critical)
            _alerts.Add(notification);
    }

    public void OnRecordAvailable(ILogPipelineEventSource source)
    {
        if (source.CurrentEvent is { } notification)
            OnRecord(notification);
    }
}
