using LeagueMaster.Core.Exceptions;
using Microsoft.Data.SqlClient;

namespace LeagueMaster.Data;

public sealed class ConnectionStringProvider
{
    public const string VariableName = "LEAGUEMASTER_CONNECTION";

    private readonly string _connectionString;

    public ConnectionStringProvider(string connectionString)
    {
        _connectionString = connectionString;
    }

    public static ConnectionStringProvider FromEnvironment()
    {
        var value = Environment.GetEnvironmentVariable(VariableName);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DataAccessException(
                $"Не задана переменная окружения {VariableName} со строкой подключения к SQL Server. " +
                "Пример значения приведён в файле src/connection.example.txt.");
        }

        return new ConnectionStringProvider(value);
    }

    public SqlConnection CreateConnection()
    {
        try
        {
            return new SqlConnection(_connectionString);
        }
        catch (ArgumentException)
        {
            throw new DataAccessException($"В переменной {VariableName} задана некорректная строка подключения к SQL Server.");
        }
    }
}
