using LogHub;
using LogHub.Abstractions;
using LogHub.Configuration;
using LogHub.Formatters;
using LogHub.Observers;
using LogHub.Parsers;
using LogHub.Readers;
using LogHub.Writers;
using Microsoft.Data.Sqlite;

if (args.Length > 2)
{
    Console.Error.WriteLine("Использование: LogHub [путь к логу] [имя приёмника]");
    return 2;
}

var input = args.Length > 0 ? args[0] : "test_log.txt";
var sink = args.Length > 1 ? args[1] : "console";

try
{
    var writer = WriterCatalog.Create(sink, typeof(WriterCatalog).Assembly);
    var configuration = LogPipelineConfiguration.Load("loghub.pipeline.json");
    var events = LogPipelineEventPublisher.CreateDefault(writer, configuration.NotificationMode);
    var processor = new LogProcessor(
        new SimpleLogReader(),
        new AuditLogParser(),
        new SimpleLogFormatter(),
        writer,
        configuration.CreateFilterPipeline(),
        events);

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
