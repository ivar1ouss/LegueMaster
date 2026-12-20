using System.Data;
using LeagueMaster.Core.Exceptions;
using Microsoft.Data.SqlClient;

namespace LeagueMaster.Data;

internal sealed class SqlStore(ConnectionStringProvider connections)
{
    public async Task<T> RunAsync<T>(
        Func<SqlConnection, Task<T>> operation, CancellationToken cancellationToken,
        string? referenceError = null, string? duplicateError = null)
    {
        try
        {
            await using var connection = connections.CreateConnection();
            try
            {
                await connection.OpenAsync(cancellationToken);
            }
            catch (InvalidOperationException)
            {
                throw new DataAccessException("Не удалось открыть подключение к SQL Server. Проверьте настройки подключения.");
            }

            return await operation(connection);
        }
        catch (SqlException ex) when (ex.Number == 547 && referenceError is not null)
        {
            throw new BusinessRuleException(referenceError);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627 && duplicateError is not null)
        {
            throw new BusinessRuleException(duplicateError);
        }
        catch (SqlException)
        {
            throw new DataAccessException("Не удалось выполнить операцию в SQL Server. Проверьте подключение и повторите попытку.");
        }
    }

    public Task<IReadOnlyList<T>> ReadAsync<T>(string sql, Func<SqlDataReader, T> map,
        CancellationToken cancellationToken, params SqlParameter[] parameters)
    {
        return RunAsync<IReadOnlyList<T>>(async connection =>
        {
            using var command = Command(connection, null, sql, parameters);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var rows = new List<T>();
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(map(reader));
            }

            return rows;
        }, cancellationToken);
    }

    public Task<int> InsertAsync(string sql, CancellationToken cancellationToken,
        SqlParameter[] parameters, string? referenceError = null)
    {
        return RunAsync(async connection =>
        {
            using var command = Command(connection, null, sql, parameters);
            return (int)(await command.ExecuteScalarAsync(cancellationToken))!;
        }, cancellationToken, referenceError);
    }

    public Task ChangeAsync(string sql, string missingError, CancellationToken cancellationToken,
        SqlParameter[] parameters, string? referenceError = null)
    {
        return RunAsync(async connection =>
        {
            using var command = Command(connection, null, sql, parameters);
            return await RequireChangeAsync(command, missingError, cancellationToken);
        }, cancellationToken, referenceError);
    }

    public static async Task<int> RequireChangeAsync(SqlCommand command, string missingError,
        CancellationToken cancellationToken)
    {
        var affected = await command.ExecuteNonQueryAsync(cancellationToken);
        if (affected == 0)
        {
            throw new BusinessRuleException(missingError);
        }

        return affected;
    }

    public static async Task<T> InTransactionAsync<T>(SqlConnection connection,
        Func<SqlTransaction, Task<T>> operation, CancellationToken cancellationToken)
    {
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        try
        {
            var result = await operation(transaction);
            cancellationToken.ThrowIfCancellationRequested();
            await transaction.CommitAsync(CancellationToken.None);
            return result;
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch (InvalidOperationException)
            {
            }
            catch (SqlException)
            {
            }

            throw;
        }
    }

    public static async Task LockCompetitionAsync(SqlConnection connection, SqlTransaction transaction,
        int competitionId, CancellationToken cancellationToken)
    {
        if (!await TryLockCompetitionAsync(connection, transaction, competitionId, cancellationToken))
        {
            throw new BusinessRuleException("Турнир не найден.");
        }
    }

    public static async Task<bool> TryLockCompetitionAsync(SqlConnection connection, SqlTransaction transaction,
        int competitionId, CancellationToken cancellationToken)
    {
        const string sql = "SELECT id FROM dbo.competitions WITH (UPDLOCK, HOLDLOCK) WHERE id = @competitionId;";
        using var command = Command(connection, transaction, sql, Int("@competitionId", competitionId));
        return await command.ExecuteScalarAsync(cancellationToken) is not null;
    }

    public static SqlCommand Command(SqlConnection connection, SqlTransaction? transaction,
        string sql, params SqlParameter[] parameters)
    {
        var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.AddRange(parameters);
        return command;
    }

    public static SqlParameter Int(string name, int? value)
    {
        return new SqlParameter(name, SqlDbType.Int) { Value = (object?)value ?? DBNull.Value };
    }

    public static SqlParameter Name(string value)
    {
        return new SqlParameter("@name", SqlDbType.NVarChar, 200) { Value = value };
    }

    public static SqlParameter Search(string? value)
    {
        return new SqlParameter("@search", SqlDbType.NVarChar, -1) { Value = (object?)value ?? DBNull.Value };
    }
}
