using LogHub.Abstractions;
using LogHub.Parsers;

namespace LogHub.Importing;

/// <summary>Импорт аудита из памяти, удобный для тестов без файловой системы.</summary>
public sealed class InMemoryAuditLogImporter : LogImporterBase
{
    private readonly string[] _records;
    private readonly ILogParser _parser;

    public InMemoryAuditLogImporter(IEnumerable<string> records, ILogParser? parser = null)
    {
        _records = records.ToArray();
        _parser = parser ?? new AuditLogParser();
    }

    protected override TextReader OpenSource(string? source) =>
        new StringReader(string.Join(Environment.NewLine, _records));

    protected override IEnumerable<string> ReadRecords(TextReader reader)
    {
        string? line;
        while ((line = reader.ReadLine()) is not null)
            yield return line;
    }

    protected override LogEntry? ParseRecord(string record) => _parser.Parse(record);
}
