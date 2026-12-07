namespace LogHub.Observers;

public interface ILogPipelineEventSource
{
    LogPipelineEvent? CurrentEvent { get; }
}

public interface ILogPipelineObserver
{
    void OnRecord(LogPipelineEvent notification);
    void OnRecordAvailable(ILogPipelineEventSource source);
}
