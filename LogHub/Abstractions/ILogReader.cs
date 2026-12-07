namespace LogHub.Abstractions;

public interface ILogReader
{
    IEnumerable<string> ReadLines(string filePath);
}
