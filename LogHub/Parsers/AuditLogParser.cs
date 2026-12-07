using LogHub.Abstractions;

namespace LogHub.Parsers;

public class AuditLogParser : ILogParser
{
    public LogEntry? Parse(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return null;

        var fields = line.Split('|');
        if (fields.Length is < 3 or > 4 || fields.Take(3).Any(string.IsNullOrWhiteSpace))
            return null;

        return new SimpleLogEntry
        {
            User = fields[0],
            Action = fields[1],
            Object = fields[2],
            Details = fields.Length == 4 ? fields[3] : string.Empty
        };
    }
}
