namespace LogHub.Abstractions;

public interface ILogWriter
{
    void Write(string formattedMessage);
}
