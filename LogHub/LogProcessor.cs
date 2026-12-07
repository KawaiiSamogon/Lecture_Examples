using LogHub.Abstractions;
using LogHub.Filters;
using LogHub.Observers;
using LogHub.Visitors;

namespace LogHub;

public class LogProcessor
{
    private readonly ILogReader _reader;
    private readonly ILogParser _parser;
    private readonly ILogFormatter _formatter;
    private readonly LogFilterPipeline _filters;
    private readonly LogPipelineEventPublisher _events;
    private readonly LogEntryStatisticsVisitor _statistics;

    public LogProcessor(
        ILogReader reader,
        ILogParser parser,
        ILogFormatter formatter,
        ILogWriter writer,
        IEnumerable<ILogFilter> filters)
        : this(
            reader,
            parser,
            formatter,
            writer,
            LogFilterPipeline.FromLegacyFilters(filters),
            LogPipelineEventPublisher.CreateDefault(writer))
    {
    }

    public LogProcessor(
        ILogReader reader,
        ILogParser parser,
        ILogFormatter formatter,
        ILogWriter writer,
        LogFilterPipeline filters,
        LogPipelineEventPublisher events,
        LogEntryStatisticsVisitor? statistics = null)
    {
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        _parser = parser ?? throw new ArgumentNullException(nameof(parser));
        _formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
        ArgumentNullException.ThrowIfNull(writer);
        _filters = filters ?? throw new ArgumentNullException(nameof(filters));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _statistics = statistics ?? new LogEntryStatisticsVisitor();
    }

    public LogEntryStatisticsVisitor Statistics => _statistics;
    public LogPipelineEventPublisher Events => _events;

    public (int Written, int Skipped) Process(string filePath)
    {
        int processed = 0;
        int skipped = 0;

        foreach (var line in _reader.ReadLines(filePath))
        {
            var entry = _parser.Parse(line);
            if (entry is null || !_filters.Allows(entry))
            {
                skipped++;
                continue;
            }

            var formatted = _formatter.Format(entry);
            entry.Accept(_statistics);
            _events.Publish(new LogPipelineEvent(processed + 1, entry, formatted));
            processed++;
        }

        return (processed, skipped);
    }
}
