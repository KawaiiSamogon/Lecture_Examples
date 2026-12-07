using LogHub;
using LogHub.Abstractions;
using LogHub.Graphs;
using LogHub.Importing;
using LogHub.Parsers;
using LogHub.Writers;

namespace LogHubTests;

public sealed class ImportAndGraphTests
{
    [Fact]
    public void TemplateMethodRunsOpenReadParseValidateCloseAndDisposeInOrder()
    {
        var events = new List<string>();
        var importer = new RecordingTemplateImporter(events);

        var records = importer.Import(null);

        Assert.Single(records);
        Assert.Equal(["open", "read", "parse", "validate", "close", "dispose"], events);
    }

    [Fact]
    public void DefaultValidationHookAcceptsRecords()
    {
        var path = WriteTempFile("{\"user\":\"alice\",\"action\":\"login\",\"object\":\"account\"}");
        try
        {
            var imported = new JsonLinesLogImporter().Import(path);
            Assert.Equal("login", Assert.IsType<LogEntry>(Assert.Single(imported)).Action);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void AuditImporterOverridesHookAndRejectsNonMachineActions()
    {
        var path = WriteTempFile("alice|LOGIN|account", "alice|bad action|account");
        try
        {
            var imported = new AuditFileLogImporter(new AuditLogParser()).Import(path);
            Assert.Equal(2, imported.Count);
            Assert.NotNull(imported[0]);
            Assert.Null(imported[1]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void AuditFileImporterRequiresAPath()
    {
        var importer = new AuditFileLogImporter(new AuditLogParser());
        Assert.Throws<ArgumentException>(() => importer.Import(null));
    }

    [Fact]
    public void InMemoryImporterReadsWithoutAFile()
    {
        var importer = new InMemoryAuditLogImporter([
            "alice|LOGIN|account",
            "malformed"
        ]);

        var imported = importer.Import(null);

        Assert.Equal(2, imported.Count);
        Assert.Equal("alice", Assert.IsType<LogEntry>(imported[0]).User);
        Assert.Null(imported[1]);
    }

    [Fact]
    public void JsonLinesImporterReadsFieldsAndOptionalDetails()
    {
        var path = WriteTempFile(
            "{\"user\":\"alice\",\"action\":\"LOGIN\",\"object\":\"account\",\"details\":\"web\"}",
            "{\"user\":\"bob\",\"action\":\"READ\",\"object\":\"profile\"}");
        try
        {
            var imported = new JsonLinesLogImporter().Import(path);
            Assert.Equal(("alice", "LOGIN", "account", "web"),
                (imported[0]!.User, imported[0]!.Action, imported[0]!.Object, imported[0]!.Details));
            Assert.Equal(string.Empty, imported[1]!.Details);
            Assert.True(File.Exists(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("{\"user\":\"alice\",\"action\":\"LOGIN\"}")]
    [InlineData("[]")]
    public void JsonLinesImporterRejectsMalformedOrIncompleteRecords(string line)
    {
        var path = WriteTempFile(line);
        try
        {
            Assert.Null(new JsonLinesLogImporter().Import(path).Single());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void LogProcessorUsesInjectedImportStrategy()
    {
        var auditWriter = new RecordingWriter();
        var jsonWriter = new RecordingWriter();
        var auditProcessor = CreateProcessor(
            new InMemoryAuditLogImporter(["alice|LOGIN|account"]), auditWriter);
        var jsonProcessor = CreateProcessor(
            new StaticImporter([new LogEntry { User = "bob", Action = "READ", Object = "profile" }]), jsonWriter);

        Assert.Equal((1, 0), auditProcessor.Process(null));
        Assert.Equal((1, 0), jsonProcessor.Process(null));
        Assert.Equal(["alice|LOGIN"], auditWriter.Messages);
        Assert.Equal(["bob|READ"], jsonWriter.Messages);
    }

    [Fact]
    public void LogProcessorCountsInvalidImportedRowsAsSkipped()
    {
        var writer = new RecordingWriter();
        var path = WriteTempFile(
            "alice|LOGIN|account",
            "malformed",
            "alice|bad action|account"
        );
        try
        {
            var importer = new AuditFileLogImporter(new AuditLogParser());
            var result = CreateProcessor(importer, writer).Process(path);

            Assert.Equal((1, 2), result);
            Assert.Equal(["alice|LOGIN"], writer.Messages);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ManualDepthFirstTraversalUsesExpectedOrder()
    {
        var (graph, root) = CreateSampleGraph();
        Assert.Equal(["A", "B", "D", "C", "E"], graph.DepthFirst(root).Select(node => node.Name));
    }

    [Fact]
    public void ManualBreadthFirstTraversalUsesExpectedOrder()
    {
        var (graph, root) = CreateSampleGraph();
        Assert.Equal(["A", "B", "C", "D", "E"], graph.BreadthFirst(root).Select(node => node.Name));
    }

    [Fact]
    public void NestedForeachKeepsTraversalStatesIndependent()
    {
        var (graph, root) = CreateSampleGraph();

        var pairs = graph.DepthFirst(root)
            .SelectMany(service => graph.BreadthFirst(service)
                .Select(dependency => $"{service.Name}→{dependency.Name}"));

        Assert.Equal([
            "A→A", "A→B", "A→C", "A→D", "A→E",
            "B→B", "B→D", "D→D",
            "C→C", "C→D", "C→E", "E→E"
        ], pairs);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TraversalTerminatesOnCycles(bool depthFirst)
    {
        var graph = CreateCyclicGraph();
        var traversal = depthFirst ? graph.DepthFirst() : graph.BreadthFirst();
        Assert.Equal(["A", "B", "C", "D"], traversal.Select(node => node.Name));
    }

    [Fact]
    public void FindCycleReturnsTheCyclePathWithRepeatedStart()
    {
        var graph = CreateCyclicGraph();
        Assert.Equal(["A", "B", "C", "A"], graph.FindCycle()!.Select(node => node.Name));
    }

    [Fact]
    public void FindCycleReturnsNullForAcyclicGraph()
    {
        var (graph, _) = CreateSampleGraph();
        Assert.Null(graph.FindCycle());
    }

    [Fact]
    public void EmptyGraphHasNoTraversalItemsOrCycles()
    {
        var graph = new DependencyGraph();
        Assert.Empty(graph.DepthFirst());
        Assert.Empty(graph.BreadthFirst());
        Assert.Empty(graph.DepthFirstYield());
        Assert.Empty(graph.BreadthFirstYield());
        Assert.Null(graph.FindCycle());
    }

    [Fact]
    public void SingleNodeIsReturnedByEveryTraversal()
    {
        var graph = new DependencyGraph();
        graph.AddNode("Only");
        Assert.Equal(["Only"], graph.DepthFirst().Select(node => node.Name));
        Assert.Equal(["Only"], graph.BreadthFirst().Select(node => node.Name));
        Assert.Equal(["Only"], graph.DepthFirstYield().Select(node => node.Name));
        Assert.Equal(["Only"], graph.BreadthFirstYield().Select(node => node.Name));
    }

    [Fact]
    public void ManualAndYieldDepthFirstTraversalReturnTheSameSequence()
    {
        var (graph, root) = CreateSampleGraph();
        Assert.Equal(graph.DepthFirst(root).Select(node => node.Name),
            graph.DepthFirstYield(root).Select(node => node.Name));
    }

    [Fact]
    public void ManualAndYieldBreadthFirstTraversalReturnTheSameSequence()
    {
        var (graph, root) = CreateSampleGraph();
        Assert.Equal(graph.BreadthFirst(root).Select(node => node.Name),
            graph.BreadthFirstYield(root).Select(node => node.Name));
    }

    [Fact]
    public void ManualEnumeratorCanResetAndStartAgain()
    {
        var (graph, root) = CreateSampleGraph();
        using var iterator = graph.DepthFirst(root).GetEnumerator();

        Assert.True(iterator.MoveNext());
        Assert.Equal("A", iterator.Current.Name);
        Assert.True(iterator.MoveNext());
        iterator.Reset();

        Assert.True(iterator.MoveNext());
        Assert.Equal("A", iterator.Current.Name);
    }

    [Fact]
    public void ManualEnumeratorRejectsCurrentOutsideAnActivePosition()
    {
        var (graph, root) = CreateSampleGraph();
        using var iterator = graph.DepthFirst(root).GetEnumerator();

        Assert.Throws<InvalidOperationException>(() => _ = iterator.Current);
        while (iterator.MoveNext()) { }
        Assert.Throws<InvalidOperationException>(() => _ = iterator.Current);
    }

    private static LogProcessor CreateProcessor(ILogImporter importer, RecordingWriter writer) =>
        new(importer, new UserActionFormatter(), writer, []);

    private static string WriteTempFile(params string[] lines)
    {
        var path = Path.Combine(Path.GetTempPath(), $"loghub-{Guid.NewGuid():N}.log");
        File.WriteAllLines(path, lines);
        return path;
    }

    private static (DependencyGraph Graph, DependencyNode Root) CreateSampleGraph()
    {
        var graph = new DependencyGraph();
        graph.AddDependency("A", "B");
        graph.AddDependency("A", "C");
        graph.AddDependency("B", "D");
        graph.AddDependency("C", "D");
        graph.AddDependency("C", "E");
        return (graph, graph.Nodes.First(node => node.Name == "A"));
    }

    private static DependencyGraph CreateCyclicGraph()
    {
        var graph = new DependencyGraph();
        graph.AddDependency("A", "B");
        graph.AddDependency("B", "C");
        graph.AddDependency("C", "A");
        graph.AddDependency("C", "D");
        return graph;
    }

    private sealed class UserActionFormatter : ILogFormatter
    {
        public string Format(LogEntry entry) => $"{entry.User}|{entry.Action}";
    }

    private sealed class StaticImporter(IReadOnlyList<LogEntry?> entries) : ILogImporter
    {
        public IReadOnlyList<LogEntry?> Import(string? source) => entries;
    }

    private sealed class RecordingTemplateImporter(List<string> events) : LogImporterBase
    {
        protected override TextReader OpenSource(string? source)
        {
            events.Add("open");
            return new TrackingReader(events);
        }

        protected override IEnumerable<string> ReadRecords(TextReader reader)
        {
            events.Add("read");
            yield return reader.ReadLine()!;
        }

        protected override LogEntry? ParseRecord(string record)
        {
            events.Add("parse");
            return new LogEntry { User = "mock", Action = "READ", Object = record };
        }

        protected override bool Validate(LogEntry entry)
        {
            events.Add("validate");
            return true;
        }
    }

    private sealed class TrackingReader(List<string> events) : TextReader
    {
        private bool _disposed;
        private bool _read;

        public override string? ReadLine()
        {
            if (_read)
                return null;
            _read = true;
            return "record";
        }

        public override void Close()
        {
            events.Add("close");
            base.Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !_disposed)
            {
                _disposed = true;
                events.Add("dispose");
            }
            base.Dispose(disposing);
        }
    }
}
