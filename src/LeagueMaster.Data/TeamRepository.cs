using LeagueMaster.Core.Abstractions;
using LeagueMaster.Core.Models;
using static LeagueMaster.Data.SqlStore;

namespace LeagueMaster.Data;

public sealed class TeamRepository(ConnectionStringProvider connections) : ITeamRepository
{
    private readonly SqlStore _store = new(connections);

    public Task<IReadOnlyList<Team>> FindAsync(string? nameSearch, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, name FROM dbo.teams
            WHERE @search IS NULL OR CHARINDEX(@search, name) > 0
            ORDER BY name, id;
            """;
        return _store.ReadAsync(sql, row => new Team(row.GetInt32(0), row.GetString(1)),
            cancellationToken, Search(nameSearch));
    }

    public Task<int> AddAsync(string name, CancellationToken cancellationToken = default)
    {
        const string sql = "INSERT INTO dbo.teams (name) OUTPUT INSERTED.id VALUES (@name);";
        return _store.InsertAsync(sql, cancellationToken, [Name(name)]);
    }

    public Task RenameAsync(int teamId, string name, CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE dbo.teams SET name = @name WHERE id = @teamId;";
        return _store.ChangeAsync(sql, "Команда не найдена.", cancellationToken,
            [Int("@teamId", teamId), Name(name)]);
    }

    public Task DeleteAsync(int teamId, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM dbo.teams WHERE id = @teamId;";
        return _store.ChangeAsync(sql, "Команда не найдена.", cancellationToken, [Int("@teamId", teamId)],
            "Нельзя удалить команду, пока в ней есть игроки или она зарегистрирована в турнире.");
    }
}
