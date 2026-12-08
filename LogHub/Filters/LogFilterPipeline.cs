using LogHub.Abstractions;

namespace LogHub.Filters;

public sealed class LogFilterPipeline
{
    private readonly ILogFilterHandler? _first;

    private LogFilterPipeline(ILogFilterHandler? first, IReadOnlyList<string> filterOrder)
    {
        _first = first;
        FilterOrder = filterOrder;
    }

    public IReadOnlyList<string> FilterOrder { get; }

    public bool Allows(LogEntry entry) => _first?.Handle(entry) ?? true;

    public static LogFilterPipeline FromConfiguration(
        IEnumerable<string> filterOrder,
        IReadOnlyDictionary<string, Func<ILogFilterHandler>> registry)
    {
        var names = filterOrder.ToArray();
        var handlers = new List<ILogFilterHandler>(names.Length);
        foreach (var name in names)
        {
            if (!registry.TryGetValue(name, out var createHandler))
                throw new ArgumentException($"Неизвестный фильтр «{name}».", nameof(filterOrder));
            handlers.Add(createHandler());
        }

        for (var index = 0; index < handlers.Count - 1; index++)
            handlers[index].SetNext(handlers[index + 1]);

        return new LogFilterPipeline(handlers.FirstOrDefault(), names);
    }

    public static LogFilterPipeline FromLegacyFilters(IEnumerable<ILogFilter> filters)
    {
        var handlers = filters.Select(filter => (ILogFilterHandler)new LegacyLogFilterHandler(filter)).ToArray();
        for (var index = 0; index < handlers.Length - 1; index++)
            handlers[index].SetNext(handlers[index + 1]);
        return new LogFilterPipeline(handlers.FirstOrDefault(), Array.Empty<string>());
    }
}

internal sealed class LegacyLogFilterHandler(ILogFilter filter) : LogFilterHandler
{
    protected override bool Matches(LogEntry entry) => filter.IsValid(entry);
}
