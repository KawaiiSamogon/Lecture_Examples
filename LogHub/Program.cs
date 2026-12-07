using LogHub;
using LogHub.Filters;
using LogHub.Abstractions;
using LogHub.Formatters;
using LogHub.Graphs;
using LogHub.Importing;
using LogHub.Parsers;
using LogHub.Writers;
using Microsoft.Data.Sqlite;

if (args.Length == 1 && args[0] == "--graph-demo")
{
    var graph = new DependencyGraph();
    graph.AddDependency("LogProcessor", "AuditImporter");
    graph.AddDependency("AuditImporter", "AuditParser");
    graph.AddDependency("AuditParser", "LogProcessor");

    var root = graph.Nodes.First();
    Console.WriteLine("DFS: " + string.Join(" → ", graph.DepthFirst(root).Select(node => node.Name)));
    Console.WriteLine("BFS: " + string.Join(" → ", graph.BreadthFirst(root).Select(node => node.Name)));
    var cycle = graph.FindCycle();
    Console.WriteLine(cycle is null
        ? "Циклическая зависимость не найдена."
        : "Циклическая зависимость: " + string.Join(" → ", cycle.Select(node => node.Name)));
    return 0;
}

if (args.Length > 3)
{
    Console.Error.WriteLine("Использование: LogHub [путь к логу] [имя приёмника] [audit|json] или LogHub --graph-demo");
    return 2;
}

var input = args.Length > 0 ? args[0] : "test_log.txt";
var sink = args.Length > 1 ? args[1] : "console";
var importerName = args.Length > 2 ? args[2] : "audit";

try
{
    var writer = WriterCatalog.Create(sink, typeof(WriterCatalog).Assembly);
    var importers = new Dictionary<string, Func<ILogImporter>>(StringComparer.OrdinalIgnoreCase)
    {
        ["audit"] = () => new AuditFileLogImporter(new AuditLogParser()),
        ["json"] = () => new JsonLinesLogImporter()
    };
    if (!importers.TryGetValue(importerName, out var createImporter))
        throw new ArgumentException($"Неизвестный формат «{importerName}». Доступны: audit, json.");

    var processor = new LogProcessor(
        createImporter(), new SimpleLogFormatter(),
        writer, [new DebugLogFilter(), new PiiMaskingFilter()]);
    var (written, skipped) = processor.Process(input);
    Console.WriteLine($"Записано: {written}, пропущено: {skipped}");
    return 0;
}
catch (ArgumentException error)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}
catch (Exception error) when (error is IOException or SqliteException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}
