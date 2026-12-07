using System.Text.Json;

namespace LogHub.Importing;

/// <summary>Импорт JSON Lines с полями user, action, object и необязательным details.</summary>
public sealed class JsonLinesLogImporter : LogImporterBase
{
    protected override TextReader OpenSource(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
            throw new ArgumentException("Для JSON Lines укажите путь к входному файлу.", nameof(source));

        return File.OpenText(source);
    }

    protected override IEnumerable<string> ReadRecords(TextReader reader)
    {
        string? line;
        while ((line = reader.ReadLine()) is not null)
            yield return line;
    }

    protected override LogEntry? ParseRecord(string record)
    {
        try
        {
            using var document = JsonDocument.Parse(record);
            var root = document.RootElement;
            var user = GetString(root, "user");
            var action = GetString(root, "action");
            var objectName = GetString(root, "object");
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(action) || string.IsNullOrWhiteSpace(objectName))
                return null;

            return new LogEntry
            {
                User = user,
                Action = action,
                Object = objectName,
                Details = GetString(root, "details") ?? string.Empty
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? GetString(JsonElement element, string property) =>
        element.ValueKind == JsonValueKind.Object &&
        element.TryGetProperty(property, out var value) &&
        value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
