using System.Text.Json;
using LogHub;
using LogHub.Abstractions;
using LogHub.Configuration;
using LogHub.Filters;
using LogHub.Formatters;
using LogHub.Parsers;
using LogHub.Readers;
using LogHub.Writers;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

if (args.Length > 2)
{
    Console.Error.WriteLine("Использование: LogHub [путь к логу] [имя приёмника]");
    return 2;
}

var input = args.Length > 0 ? args[0] : "test_log.txt";

try
{
    var configPath = "loghub.settings.json";
    if (!File.Exists(configPath))
        configPath = Path.Combine(AppContext.BaseDirectory, configPath);

    var settings = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(configPath))
        ?? throw new JsonException("В конфигурации ожидается JSON-объект.");
    var sink = args.Length > 1 ? args[1] : settings.GetValueOrDefault("profile", "console");
    var writerType = WriterCatalog.FindWriterType(sink, typeof(WriterCatalog).Assembly);

    // API: https://learn.microsoft.com/dotnet/core/extensions/dependency-injection
    var services = new ServiceCollection();
    services.AddSingleton<IConfigService>(_ => new ConfigService(settings));
    services.AddSingleton<ILogReader, SimpleLogReader>();
    services.AddSingleton<ILogParser, AuditLogParser>();
    services.AddSingleton<ILogFormatter, SimpleLogFormatter>();
    services.AddSingleton<ILogFilter, DebugLogFilter>();
    services.AddSingleton<ILogFilter, PiiMaskingFilter>();
    services.AddSingleton(typeof(ILogWriter), writerType);
    services.AddTransient<LogProcessor>();

    using var provider = services.BuildServiceProvider(new ServiceProviderOptions
    {
        ValidateOnBuild = true,
        ValidateScopes = true
    });
    var processor = provider.GetRequiredService<LogProcessor>();
    var (written, skipped) = processor.Process(input);
    Console.WriteLine($"Записано: {written}, пропущено: {skipped}");
    return 0;
}
catch (Exception error) when (error is ArgumentException or JsonException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}
catch (Exception error) when (error is IOException or SqliteException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}
