using LogHub.Visitors;

namespace LogHub;

public enum LogLevel
{
    Trace,
    Debug,
    Information,
    Warning,
    Error,
    Critical
}

public abstract class LogEntry
{
    public string User { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Object { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public LogLevel Level { get; set; } = LogLevel.Information;
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;

    public abstract void Accept(ILogEntryVisitor visitor);
}

public sealed class SimpleLogEntry : LogEntry
{
    public override void Accept(ILogEntryVisitor visitor) => visitor.Visit(this);
}

public sealed class ExceptionLogEntry : LogEntry
{
    public string StackTrace { get; set; } = string.Empty;

    public override void Accept(ILogEntryVisitor visitor) => visitor.Visit(this);
}

public sealed class MetricLogEntry : LogEntry
{
    public decimal MetricValue { get; set; }

    public override void Accept(ILogEntryVisitor visitor) => visitor.Visit(this);
}
