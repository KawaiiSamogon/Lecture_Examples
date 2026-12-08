using System.Globalization;
using LogHub;

namespace LogHub.Visitors;

public sealed class LogEntryFormattingVisitor : ILogEntryVisitor
{
    public string Text { get; private set; } = string.Empty;

    public void Visit(SimpleLogEntry entry) => Text =
        $"[{entry.Timestamp:O}] {entry.Level} {entry.User} {entry.Action} {entry.Object} {entry.Details}";

    public void Visit(ExceptionLogEntry entry) => Text =
        $"[{entry.Timestamp:O}] {entry.Level} {entry.User} {entry.Action} {entry.Object} {entry.Details}{Environment.NewLine}{entry.StackTrace}";

    public void Visit(MetricLogEntry entry) => Text =
        $"[{entry.Timestamp:O}] {entry.Level} {entry.User} {entry.Action} {entry.Object}={entry.MetricValue.ToString(CultureInfo.InvariantCulture)} {entry.Details}";
}
