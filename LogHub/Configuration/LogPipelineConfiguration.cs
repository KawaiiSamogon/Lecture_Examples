using System.Text.Json;
using System.Text.Json.Serialization;
using LogHub.Filters;
using LogHub.Observers;

namespace LogHub.Configuration;

public sealed class LogPipelineConfiguration
{
    public string[] FilterOrder { get; init; } = ["pii-mask", "debug", "importance", "age", "deduplication"];
    public LogLevel MinimumLevel { get; init; } = LogLevel.Information;
    public int MaximumAgeDays { get; init; } = 3650;
    public NotificationMode NotificationMode { get; init; } = NotificationMode.Push;

    public static LogPipelineConfiguration Load(string path)
    {
        if (!File.Exists(path))
            return new LogPipelineConfiguration();

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        options.Converters.Add(new JsonStringEnumConverter());
        var configuration = JsonSerializer.Deserialize<LogPipelineConfiguration>(File.ReadAllText(path), options)
            ?? throw new InvalidDataException($"Файл конфигурации «{path}» пуст.");
        if (configuration.MaximumAgeDays <= 0)
            throw new InvalidDataException("MaximumAgeDays должен быть больше нуля.");
        return configuration;
    }

    public LogFilterPipeline CreateFilterPipeline()
    {
        var registry = new Dictionary<string, Func<ILogFilterHandler>>(StringComparer.OrdinalIgnoreCase)
        {
            ["pii-mask"] = () => new LegacyLogFilterHandler(new PiiMaskingFilter()),
            ["debug"] = () => new LegacyLogFilterHandler(new DebugLogFilter()),
            ["importance"] = () => new MinimumLogLevelFilter(MinimumLevel),
            ["age"] = () => new MaximumAgeFilter(TimeSpan.FromDays(MaximumAgeDays)),
            ["deduplication"] = () => new DuplicateLogFilter()
        };
        return LogFilterPipeline.FromConfiguration(FilterOrder, registry);
    }
}
