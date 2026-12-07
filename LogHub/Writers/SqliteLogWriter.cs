using LogHub.Abstractions;
// API: https://learn.microsoft.com/dotnet/standard/data/sqlite/
using Microsoft.Data.Sqlite;

namespace LogHub.Writers;

[LogSink("sqlite")]
public sealed class SqliteLogWriter : ILogWriter
{
    public void Write(string formattedMessage)
    {
        using var connection = new SqliteConnection("Data Source=loghub.sqlite");
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS logs (id INTEGER PRIMARY KEY, message TEXT NOT NULL);
            INSERT INTO logs (message) VALUES ($message);
            """;
        command.Parameters.AddWithValue("$message", formattedMessage);
        command.ExecuteNonQuery();
    }
}
