using LogHub.Abstractions;

namespace LogHub;

public class LogProcessor
{
    private readonly ILogImporter _importer;
    private readonly ILogFormatter _formatter;
    private readonly ILogWriter _writer;
    private readonly IEnumerable<ILogFilter> _filters;

    public LogProcessor(
        ILogImporter importer,
        ILogFormatter formatter,
        ILogWriter writer,
        IEnumerable<ILogFilter> filters)
    {
        _importer = importer;
        _formatter = formatter;
        _writer = writer;
        _filters = filters;
    }

    public (int Written, int Skipped) Process(string? source)
    {
        int processed = 0;
        int skipped = 0;

        foreach (var entry in _importer.Import(source))
        {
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
