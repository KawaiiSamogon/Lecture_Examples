namespace LogHub.Abstractions;

/// <summary>Стратегия импорта записей из выбранного источника.</summary>
public interface ILogImporter
{
    IReadOnlyList<LogEntry?> Import(string? source);
}
