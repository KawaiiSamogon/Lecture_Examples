namespace LogHub.Observers;

public sealed class ProcessedRecordCounter : ILogPipelineObserver
{
    public int Count { get; private set; }

    public void OnRecord(LogPipelineEvent notification) => Count++;

    public void OnRecordAvailable(ILogPipelineEventSource source)
    {
        if (source.CurrentEvent is not null)
            Count++;
    }
}
