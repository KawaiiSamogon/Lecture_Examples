using LogHub.Abstractions;
using LogHub.Visitors;

namespace LogHub.Formatters;

public class SimpleLogFormatter : ILogFormatter
{
    public string Format(LogEntry entry)
    {
        var visitor = new LogEntryFormattingVisitor();
        entry.Accept(visitor);
        return visitor.Text;
    }
}
