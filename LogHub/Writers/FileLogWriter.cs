using LogHub.Abstractions;

namespace LogHub.Writers;

[LogSink("file")]
public sealed class FileLogWriter(IConfigService config) : ILogWriter
{
    private readonly string _outputFile = config.GetValue("outputFile") ?? "loghub-output.log";

    public void Write(string formattedMessage)
    {
        File.AppendAllText(_outputFile, formattedMessage + Environment.NewLine);
    }
}
