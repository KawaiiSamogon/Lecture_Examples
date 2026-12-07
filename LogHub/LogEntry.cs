namespace LogHub;

public class LogEntry
{
    public string User { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Object { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
}
