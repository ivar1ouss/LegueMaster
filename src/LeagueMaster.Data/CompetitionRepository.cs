using LeagueMaster.Core.Abstractions;
using LeagueMaster.Core.Models;
using Microsoft.Data.SqlClient;
using static LeagueMaster.Data.SqlStore;

namespace LeagueMaster.Data;

public sealed class CompetitionRepository(ConnectionStringProvider connections) : ICompetitionRepository
{
    private readonly SqlStore _store = new(connections);

    public Task<IReadOnlyList<Competition>> FindAsync(string? nameSearch, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, name FROM dbo.competitions
            WHERE @search IS NULL OR CHARINDEX(@search, name) > 0
            ORDER BY name, id;
            """;
        return _store.ReadAsync(sql, row => new Competition(row.GetInt32(0), row.GetString(1)),
            cancellationToken, Search(nameSearch));
    }

    public Task<int> AddAsync(string name, CancellationToken cancellationToken = default)
    {
        const string sql = "INSERT INTO dbo.competitions (name) OUTPUT INSERTED.id VALUES (@name);";
        return _store.InsertAsync(sql, cancellationToken, [Name(name)]);
    }

    public Task RenameAsync(int competitionId, string name, CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE dbo.competitions SET name = @name WHERE id = @competitionId;";
        return ChangeCompetitionAsync(sql, competitionId, "Турнир не найден.", cancellationToken,
            [Name(name)]);
    }

    public Task DeleteAsync(int competitionId, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM dbo.competitions WHERE id = @competitionId;";
        return ChangeCompetitionAsync(sql, competitionId, "Турнир не найден.", cancellationToken,
            [], "Нельзя удалить турнир, пока в нём есть участники или матчи.");
    }

    public Task<IReadOnlyList<Participant>> GetParticipantsAsync(int competitionId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT ct.competition_id, t.id, t.name, ct.played, ct.wins, ct.draws, ct.losses, ct.points
            FROM dbo.competition_teams AS ct
            JOIN dbo.teams AS t ON t.id = ct.team_id
            WHERE ct.competition_id = @competitionId
            ORDER BY t.name, t.id;
            """;
        return _store.ReadAsync(sql, row => new Participant(row.GetInt32(0), row.GetInt32(1), row.GetString(2),
            row.GetInt32(3), row.GetInt32(4), row.GetInt32(5), row.GetInt32(6), row.GetInt32(7)),
            cancellationToken, Int("@competitionId", competitionId));
    }

    public Task RegisterTeamAsync(int competitionId, int teamId, CancellationToken cancellationToken = default)
    {
        const string sql = "INSERT INTO dbo.competition_teams (competition_id, team_id) VALUES (@competitionId, @teamId);";
        return ChangeCompetitionAsync(sql, competitionId, "Не удалось зарегистрировать команду.",
            cancellationToken, [Int("@teamId", teamId)], "Команда не найдена.",
            "Команда уже зарегистрирована в этом турнире.");
    }

    public Task UnregisterTeamAsync(int competitionId, int teamId, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM dbo.competition_teams WHERE competition_id = @competitionId AND team_id = @teamId;";
        return ChangeCompetitionAsync(sql, competitionId, "Команда не зарегистрирована в этом турнире.",
            cancellationToken, [Int("@teamId", teamId)],
            "Нельзя снять регистрацию: у команды есть матчи в этом турнире.");
    }

    private Task ChangeCompetitionAsync(string sql, int competitionId, string missingError,
        CancellationToken cancellationToken, SqlParameter[] parameters, string? referenceError = null,
        string? duplicateError = null)
    {
        return _store.RunAsync(connection => InTransactionAsync(connection, async transaction =>
        {
            await LockCompetitionAsync(connection, transaction, competitionId, cancellationToken);
            using var command = Command(connection, transaction, sql, [Int("@competitionId", competitionId), .. parameters]);
            return await RequireChangeAsync(command, missingError, cancellationToken);
        }, cancellationToken), cancellationToken, referenceError, duplicateError);
    }
}
