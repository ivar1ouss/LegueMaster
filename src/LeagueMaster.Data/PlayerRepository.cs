using LeagueMaster.Core.Abstractions;
using LeagueMaster.Core.Models;
using static LeagueMaster.Data.SqlStore;

namespace LeagueMaster.Data;

public sealed class PlayerRepository(ConnectionStringProvider connections) : IPlayerRepository
{
    private readonly SqlStore _store = new(connections);

    public Task<IReadOnlyList<Player>> GetByTeamAsync(int teamId, CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT id, team_id, name FROM dbo.players WHERE team_id = @teamId ORDER BY name, id;";
        return _store.ReadAsync(sql, row => new Player(row.GetInt32(0), row.GetInt32(1), row.GetString(2)),
            cancellationToken, Int("@teamId", teamId));
    }

    public Task<int> AddAsync(int teamId, string name, CancellationToken cancellationToken = default)
    {
        const string sql = "INSERT INTO dbo.players (team_id, name) OUTPUT INSERTED.id VALUES (@teamId, @name);";
        return _store.InsertAsync(sql, cancellationToken, [Int("@teamId", teamId), Name(name)], "Команда не найдена.");
    }

    public Task UpdateAsync(int playerId, string name, CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE dbo.players SET name = @name WHERE id = @playerId;";
        return _store.ChangeAsync(sql, "Игрок не найден.", cancellationToken,
            [Int("@playerId", playerId), Name(name)]);
    }

    public Task DeleteAsync(int playerId, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM dbo.players WHERE id = @playerId;";
        return _store.ChangeAsync(sql, "Игрок не найден.", cancellationToken, [Int("@playerId", playerId)]);
    }
}
