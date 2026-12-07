using LogHub.Abstractions;
using LogHub.Parsers;

namespace LogHub.Importing;

/// <summary>Импорт аудита варианта 18 из построчного файла.</summary>
public sealed class AuditFileLogImporter(ILogParser parser) : LogImporterBase
{
    protected override TextReader OpenSource(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
            throw new ArgumentException("Для файлового импорта укажите путь к входному файлу.", nameof(source));

        return File.OpenText(source);
    }

    protected override IEnumerable<string> ReadRecords(TextReader reader)
    {
        string? line;
        while ((line = reader.ReadLine()) is not null)
            yield return line;
    }

    protected override LogEntry? ParseRecord(string record) => parser.Parse(record);

    // В аудите действие — машинный идентификатор: латинские заглавные буквы,
    // цифры и подчёркивание. Другие импортёры используют проверку по умолчанию.
    protected override bool Validate(LogEntry entry) =>
        entry.Action.Length > 0 && entry.Action.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c) || c == '_');
}
