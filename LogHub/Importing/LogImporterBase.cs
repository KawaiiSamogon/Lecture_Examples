using LogHub.Abstractions;

namespace LogHub.Importing;

/// <summary>
/// Шаблонный метод задаёт общий жизненный цикл источника. Наследники меняют
/// чтение и разбор, а Validate остаётся необязательным хуком.
/// </summary>
public abstract class LogImporterBase : ILogImporter
{
    public IReadOnlyList<LogEntry?> Import(string? source)
    {
        var entries = new List<LogEntry?>();
        using var reader = OpenSource(source);

        try
        {
            foreach (var record in ReadRecords(reader))
            {
                var entry = ParseRecord(record);
                entries.Add(entry is not null && Validate(entry) ? entry : null);
            }
        }
        finally
        {
            reader.Close();
        }

        return entries;
    }

    protected abstract TextReader OpenSource(string? source);

    protected abstract IEnumerable<string> ReadRecords(TextReader reader);

    protected abstract LogEntry? ParseRecord(string record);

    protected virtual bool Validate(LogEntry entry) => true;
}
