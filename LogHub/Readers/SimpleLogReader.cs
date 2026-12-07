using LogHub.Abstractions;

namespace LogHub.Readers;

public class SimpleLogReader : ILogReader
{
    public IEnumerable<string> ReadLines(string filePath) => File.ReadLines(filePath);
}
