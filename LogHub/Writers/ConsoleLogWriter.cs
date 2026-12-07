using LogHub.Abstractions;

namespace LogHub.Writers;

[LogSink("console")]
public class ConsoleLogWriter : ILogWriter
{
    public void Write(string formattedMessage)
    {
        Console.WriteLine(formattedMessage);
    }
}
