using LogHub;
using LogHub.Abstractions;
using LogHub.Configuration;
using LogHub.Filters;
using LogHub.Formatters;
using LogHub.Observers;
using LogHub.Visitors;

namespace LogHubTests;

public sealed class PipelinePatternTests
{
    [Fact]
    public void EmptyFilterChainAllowsEveryRecord()
    {
        var pipeline = LogFilterPipeline.FromConfiguration([], new Dictionary<string, Func<ILogFilterHandler>>());

        Assert.True(pipeline.Allows(new SimpleLogEntry()));
    }

    [Fact]
    public void ImportanceFilterRejectsRecordsBelowConfiguredLevel()
    {
        var pipeline = Configuration("importance").CreateFilterPipeline();

        Assert.False(pipeline.Allows(new SimpleLogEntry { Level = LogLevel.Debug }));
        Assert.True(pipeline.Allows(new SimpleLogEntry { Level = LogLevel.Error }));
    }

    [Fact]
    public void AgeFilterRejectsRecordsOutsideConfiguredWindow()
    {
        var pipeline = Configuration("age").CreateFilterPipeline();

        Assert.False(pipeline.Allows(new SimpleLogEntry { Timestamp = DateTimeOffset.UtcNow.AddDays(-31) }));
        Assert.True(pipeline.Allows(new SimpleLogEntry { Timestamp = DateTimeOffset.UtcNow }));
    }

    [Fact]
    public void DuplicateFilterRejectsSecondRecordWithSameIdentity()
    {
        var pipeline = Configuration("deduplication").CreateFilterPipeline();

        Assert.True(pipeline.Allows(Record("alice", "LOGIN")));
        Assert.False(pipeline.Allows(Record("alice", "LOGIN")));
    }

    [Fact]
    public void FilterOrderFromConfigurationChangesResult()
    {
        var deduplicationFirst = Configuration("deduplication", "importance").CreateFilterPipeline();
        var importanceFirst = Configuration("importance", "deduplication").CreateFilterPipeline();

        Assert.False(deduplicationFirst.Allows(Record("alice", "LOGIN", LogLevel.Debug)));
        Assert.False(deduplicationFirst.Allows(Record("alice", "LOGIN", LogLevel.Information)));

        Assert.False(importanceFirst.Allows(Record("alice", "LOGIN", LogLevel.Debug)));
        Assert.True(importanceFirst.Allows(Record("alice", "LOGIN", LogLevel.Information)));
    }

    [Fact]
    public void EmptyConfiguredFilterOrderIsPreserved()
    {
        var pipeline = Configuration().CreateFilterPipeline();

        Assert.Empty(pipeline.FilterOrder);
        Assert.True(pipeline.Allows(new SimpleLogEntry()));
    }

    [Fact]
    public void NewFilterCanBeRegisteredWithoutChangingExistingHandlers()
    {
        var registry = new Dictionary<string, Func<ILogFilterHandler>>
        {
            ["reject-all"] = () => new RejectAllFilter()
        };
        var pipeline = LogFilterPipeline.FromConfiguration(["reject-all"], registry);

        Assert.False(pipeline.Allows(new SimpleLogEntry()));
    }

    [Fact]
    public void AcceptUsesSimpleEntryVisitorOverload()
    {
        var visitor = new RecordingVisitor();

        new SimpleLogEntry().Accept(visitor);

        Assert.Equal("simple", visitor.LastVisited);
    }

    [Fact]
    public void AcceptUsesExceptionEntryVisitorOverload()
    {
        var visitor = new RecordingVisitor();

        new ExceptionLogEntry { StackTrace = "at Demo.Run()" }.Accept(visitor);

        Assert.Equal("exception", visitor.LastVisited);
    }

    [Fact]
    public void AcceptUsesMetricEntryVisitorOverload()
    {
        var visitor = new RecordingVisitor();

        new MetricLogEntry { MetricValue = 12.5m }.Accept(visitor);

        Assert.Equal("metric", visitor.LastVisited);
    }

    [Fact]
    public void FormattingVisitorFormatsExceptionStackTrace()
    {
        var text = new SimpleLogFormatter().Format(new ExceptionLogEntry
        {
            User = "alice",
            Action = "ERROR",
            StackTrace = "at Demo.Run()"
        });

        Assert.Contains("alice", text);
        Assert.Contains("at Demo.Run()", text);
    }

    [Fact]
    public void FormattingVisitorFormatsMetricValue()
    {
        var text = new SimpleLogFormatter().Format(new MetricLogEntry
        {
            Action = "CPU",
            Object = "usage",
            MetricValue = 93.5m
        });

        Assert.Contains("usage=93.5", text);
    }

    [Fact]
    public void StatisticsVisitorCountsEachRecordTypeThroughDoubleDispatch()
    {
        var visitor = new LogEntryStatisticsVisitor();

        new SimpleLogEntry().Accept(visitor);
        new ExceptionLogEntry().Accept(visitor);
        new MetricLogEntry().Accept(visitor);
        new MetricLogEntry().Accept(visitor);

        Assert.Equal((1, 1, 2, 4), (visitor.SimpleCount, visitor.ExceptionCount, visitor.MetricCount, visitor.Total));
    }

    [Theory]
    [InlineData(NotificationMode.Push)]
    [InlineData(NotificationMode.Pull)]
    public void UnsubscribedObserverDoesNotReceiveNotifications(NotificationMode mode)
    {
        var publisher = new LogPipelineEventPublisher(mode);
        var counter = new ProcessedRecordCounter();
        publisher.Subscribe(counter);
        Assert.True(publisher.Unsubscribe(counter));

        publisher.Publish(Event(1, LogLevel.Information));

        Assert.Equal(0, counter.Count);
    }

    [Theory]
    [InlineData(NotificationMode.Push)]
    [InlineData(NotificationMode.Pull)]
    public void ThrowingObserverDoesNotPreventFollowingObservers(NotificationMode mode)
    {
        var publisher = new LogPipelineEventPublisher(mode);
        var counter = new ProcessedRecordCounter();
        publisher.Subscribe(new ThrowingObserver());
        publisher.Subscribe(counter);

        publisher.Publish(Event(1, LogLevel.Information));

        Assert.Single(publisher.ObserverErrors);
        Assert.Equal(1, counter.Count);
    }

    [Fact]
    public void PushAndPullObserversProduceSameResultsForSameRecords()
    {
        var push = Observe(NotificationMode.Push);
        var pull = Observe(NotificationMode.Pull);

        Assert.Equal(push.Count, pull.Count);
        Assert.Equal(push.Alerts, pull.Alerts);
        Assert.Equal(push.Messages, pull.Messages);
    }

    [Fact]
    public void CriticalSubscriberRaisesAlertsOnlyForCriticalRecords()
    {
        var publisher = new LogPipelineEventPublisher(NotificationMode.Push);
        var alerts = new CriticalLogAlertSubscriber();
        publisher.Subscribe(alerts);

        publisher.Publish(Event(1, LogLevel.Warning));
        publisher.Publish(Event(2, LogLevel.Critical));

        Assert.Single(alerts.Alerts);
        Assert.Equal(2, alerts.Alerts[0].Sequence);
    }

    [Theory]
    [InlineData(NotificationMode.Push)]
    [InlineData(NotificationMode.Pull)]
    public void ConsoleSubscriberWritesFormattedMessage(NotificationMode mode)
    {
        var writer = new RecordingWriter();
        var publisher = new LogPipelineEventPublisher(mode);
        publisher.Subscribe(new ConsoleLogSubscriber(writer));

        publisher.Publish(Event(1, LogLevel.Information));

        Assert.Equal(["record-1"], writer.Messages);
    }

    [Fact]
    public void LogProcessorRunsFilterVisitorAndObserversTogether()
    {
        var writer = new RecordingWriter();
        var publisher = LogPipelineEventPublisher.CreateDefault(writer);
        var processor = new LogProcessor(
            new StaticReader(["first", "second"]),
            new StaticParser([Record("alice", "LOGIN"), new ExceptionLogEntry { Action = "FAIL" }]),
            new SimpleLogFormatter(), writer, Configuration().CreateFilterPipeline(), publisher);

        var result = processor.Process("in-memory");

        Assert.Equal((2, 0), result);
        Assert.Equal(2, processor.Statistics.Total);
        Assert.Equal(1, processor.Statistics.SimpleCount);
        Assert.Equal(1, processor.Statistics.ExceptionCount);
        Assert.Equal(2, writer.Messages.Count);
    }

    private static LogPipelineConfiguration Configuration(params string[] order) => new()
    {
        FilterOrder = order,
        MinimumLevel = LogLevel.Information,
        MaximumAgeDays = 30
    };

    private static SimpleLogEntry Record(string user, string action, LogLevel level = LogLevel.Information) => new()
    {
        User = user,
        Action = action,
        Object = "account",
        Level = level
    };

    private static LogPipelineEvent Event(long sequence, LogLevel level) =>
        new(sequence, new SimpleLogEntry { Level = level }, $"record-{sequence}");

    private static ObservationResult Observe(NotificationMode mode)
    {
        var publisher = new LogPipelineEventPublisher(mode);
        var counter = new ProcessedRecordCounter();
        var alerts = new CriticalLogAlertSubscriber();
        var writer = new RecordingWriter();
        publisher.Subscribe(counter);
        publisher.Subscribe(alerts);
        publisher.Subscribe(new ConsoleLogSubscriber(writer));
        publisher.Publish(Event(1, LogLevel.Information));
        publisher.Publish(Event(2, LogLevel.Critical));
        publisher.Publish(Event(3, LogLevel.Warning));
        return new ObservationResult(counter.Count, alerts.Alerts.Select(x => x.Sequence).ToArray(), writer.Messages.ToArray());
    }

    private sealed record ObservationResult(int Count, long[] Alerts, string[] Messages);

    private sealed class RecordingVisitor : ILogEntryVisitor
    {
        public string LastVisited { get; private set; } = string.Empty;
        public void Visit(SimpleLogEntry entry) => LastVisited = "simple";
        public void Visit(ExceptionLogEntry entry) => LastVisited = "exception";
        public void Visit(MetricLogEntry entry) => LastVisited = "metric";
    }

    private sealed class RejectAllFilter : LogFilterHandler
    {
        protected override bool Matches(LogEntry entry) => false;
    }

    private sealed class ThrowingObserver : ILogPipelineObserver
    {
        public void OnRecord(LogPipelineEvent notification) => throw new InvalidOperationException("observer failed");
        public void OnRecordAvailable(ILogPipelineEventSource source) => throw new InvalidOperationException("observer failed");
    }

    private sealed class StaticReader(IReadOnlyList<string> lines) : ILogReader
    {
        public IEnumerable<string> ReadLines(string filePath) => lines;
    }

    private sealed class StaticParser(IReadOnlyList<LogEntry?> entries) : ILogParser
    {
        private int _index;

        public LogEntry? Parse(string line) => entries[_index++];
    }
}
