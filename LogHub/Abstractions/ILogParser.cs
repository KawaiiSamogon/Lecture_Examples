namespace LogHub.Abstractions;

public interface ILogParser
{
    // Возвращает распарсенную запись или null, если строка невалидна
    LogEntry? Parse(string line);
}
