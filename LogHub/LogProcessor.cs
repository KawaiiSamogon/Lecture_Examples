using LogHub.Abstractions;

namespace LogHub;

public class LogProcessor
{
    private readonly ILogReader _reader;
    private readonly ILogParser _parser;
    private readonly ILogFormatter _formatter;
    private readonly ILogWriter _writer;
    private readonly IEnumerable<ILogFilter> _filters;

    public LogProcessor(
        ILogReader reader,
        ILogParser parser,
        ILogFormatter formatter,
        ILogWriter writer,
        IEnumerable<ILogFilter> filters)
    {
        _reader = reader;
        _parser = parser;
        _formatter = formatter;
        _writer = writer;
        _filters = filters;
    }

    public (int Written, int Skipped) Process(string filePath)
    {
        var lines = _reader.ReadLines(filePath);
        int processed = 0;
        int skipped = 0;

        foreach (var line in lines)
        {
            // 1. Парсинг
            var entry = _parser.Parse(line);
            if (entry == null)
            {
                skipped++;
                continue;
            }

            // 2. Фильтрация (и маскирование)
            bool isValid = true;
            foreach (var filter in _filters)
            {
                if (!filter.IsValid(entry))
                {
                    isValid = false;
                    break;
                }
            }

            if (!isValid)
            {
                skipped++;
                continue;
            }

            // 3. Форматирование
            var formatted = _formatter.Format(entry);

            // 4. Запись
            _writer.Write(formatted);

            processed++;
        }

        return (processed, skipped);
    }
}
