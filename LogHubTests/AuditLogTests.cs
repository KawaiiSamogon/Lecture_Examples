using LogHub;
using LogHub.Abstractions;
using LogHub.Filters;
using LogHub.Parsers;
using LogHub.Writers;
using Microsoft.Extensions.DependencyInjection;

namespace LogHubTests;

public class AuditLogTests
{
    [Theory]
    [InlineData("user|LOGIN|account", "")]
    [InlineData("user|LOGIN|account|details", "details")]
    public void ParserReadsAuditFields(string line, string details)
    {
        var entry = Assert.IsType<LogEntry>(new AuditLogParser().Parse(line));
        Assert.Equal(("user", "LOGIN", "account", details),
            (entry.User, entry.Action, entry.Object, entry.Details));
    }

    [Theory]
    [InlineData("")]
    [InlineData("broken")]
    [InlineData("user|LOGIN")]
    [InlineData("user|LOGIN||details")]
    [InlineData("user|LOGIN|account|details|extra")]
    public void ParserRejectsMalformedRows(string line)
    {
        Assert.Null(new AuditLogParser().Parse(line));
    }

    [Fact]
    public void PiiFilterMasksAuditFieldsAndPreservesOrdinaryText()
    {
        var entry = new LogEntry
        {
            User = "user+demo@example.org",
            Action = "LOGIN",
            Object = "89123456789",
            Details = "Телефон +7 (912) 345-67-89"
        };

        Assert.True(new PiiMaskingFilter().IsValid(entry));
        Assert.Equal("***@***.***", entry.User);
        Assert.Equal("LOGIN", entry.Action);
        Assert.Equal("**********", entry.Object);
        Assert.Equal("Телефон **********", entry.Details);
    }

    [Theory]
    [InlineData("CONSOLE", typeof(ConsoleLogWriter))]
    [InlineData("sqlite", typeof(SqliteLogWriter))]
    [InlineData("file", typeof(FileLogWriter))]
    public void CatalogResolvesConfiguredSink(string name, Type expected)
    {
        Assert.Equal(expected, WriterCatalog.FindWriterType(name, typeof(WriterCatalog).Assembly));
    }

    [Fact]
    public void CatalogRejectsUnknownSink()
    {
        Assert.Throws<ArgumentException>(() => WriterCatalog.FindWriterType(
            "missing", typeof(WriterCatalog).Assembly));
    }

    [Fact]
    public void AddedSinkReceivesOnlyAcceptedMaskedRecords()
    {
        var type = WriterCatalog.FindWriterType("recording", typeof(RecordingWriter).Assembly);
        using var provider = new ServiceCollection()
            .AddSingleton(typeof(ILogWriter), type)
            .BuildServiceProvider();
        var writer = Assert.IsType<RecordingWriter>(provider.GetRequiredService<ILogWriter>());
        var input = new MemoryReader([
            "user@example.org|LOGIN|account",
            "broken",
            "demo|DEBUG|account",
            "demo|UPDATE|profile"
        ]);
        var processor = new LogProcessor(
            input, new AuditLogParser(), new UserAndActionFormatter(), writer,
            [new DebugLogFilter(), new PiiMaskingFilter()]);

        Assert.Equal((2, 2), processor.Process("in-memory"));
        Assert.Equal(new[] { "***@***.***:LOGIN", "demo:UPDATE" }, writer.Messages);
    }

    private sealed class MemoryReader(string[] lines) : ILogReader
    {
        public IEnumerable<string> ReadLines(string filePath) => lines;
    }

    private sealed class UserAndActionFormatter : ILogFormatter
    {
        public string Format(LogEntry entry) => $"{entry.User}:{entry.Action}";
    }
}

[LogSink("recording")]
public sealed class RecordingWriter : ILogWriter
{
    public List<string> Messages { get; } = [];
    public void Write(string formattedMessage) => Messages.Add(formattedMessage);
}
