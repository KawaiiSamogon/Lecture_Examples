using LogHub.Abstractions;

namespace LogHub.Observers;

public sealed class LogPipelineEventPublisher(NotificationMode mode) : ILogPipelineEventSource
{
    private readonly List<ILogPipelineObserver> _observers = [];
    private readonly List<Exception> _observerErrors = [];

    public NotificationMode Mode { get; } = mode;
    public LogPipelineEvent? CurrentEvent { get; private set; }
    public IReadOnlyList<Exception> ObserverErrors => _observerErrors.AsReadOnly();

    public static LogPipelineEventPublisher CreateDefault(ILogWriter writer, NotificationMode mode = NotificationMode.Push)
    {
        var publisher = new LogPipelineEventPublisher(mode);
        publisher.Subscribe(new ProcessedRecordCounter());
        publisher.Subscribe(new CriticalLogAlertSubscriber());
        publisher.Subscribe(new ConsoleLogSubscriber(writer));
        return publisher;
    }

    public void Subscribe(ILogPipelineObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        if (!_observers.Contains(observer))
            _observers.Add(observer);
    }

    public bool Unsubscribe(ILogPipelineObserver observer) => _observers.Remove(observer);

    public void Publish(LogPipelineEvent notification)
    {
        CurrentEvent = notification;
        foreach (var observer in _observers.ToArray())
        {
            try
            {
                if (Mode == NotificationMode.Push)
                    observer.OnRecord(notification);
                else
                    observer.OnRecordAvailable(this);
            }
            catch (Exception error)
            {
                _observerErrors.Add(error);
            }
        }
    }
}
