using LeagueMaster.Core.Abstractions;
using LeagueMaster.Core.Models;

namespace LeagueMaster.Core.Services;

public sealed class TeamService
{
    private readonly ITeamRepository _teams;
    private readonly IPlayerRepository _players;

    public TeamService(ITeamRepository teams, IPlayerRepository players)
    {
        _teams = teams;
        _players = players;
    }

    public Task<IReadOnlyList<Team>> FindAsync(string? nameSearch, CancellationToken cancellationToken = default)
    {
        return _teams.FindAsync(CompetitionService.NormalizeSearch(nameSearch), cancellationToken);
    }

    public Task<int> AddAsync(string? name, CancellationToken cancellationToken = default)
    {
        return _teams.AddAsync(CompetitionService.RequireName(name, "команды"), cancellationToken);
    }

    public Task RenameAsync(int teamId, string? name, CancellationToken cancellationToken = default)
    {
        return _teams.RenameAsync(teamId, CompetitionService.RequireName(name, "команды"), cancellationToken);
    }

    public Task DeleteAsync(int teamId, CancellationToken cancellationToken = default)
    {
        return _teams.DeleteAsync(teamId, cancellationToken);
    }

    public Task<IReadOnlyList<Player>> GetPlayersAsync(int teamId, CancellationToken cancellationToken = default)
    {
        return _players.GetByTeamAsync(teamId, cancellationToken);
    }

    public Task<int> AddPlayerAsync(int teamId, string? name, CancellationToken cancellationToken = default)
    {
        return _players.AddAsync(teamId, CompetitionService.RequireName(name, "игрока"), cancellationToken);
    }

    public Task UpdatePlayerAsync(int playerId, string? name, CancellationToken cancellationToken = default)
    {
        return _players.UpdateAsync(playerId, CompetitionService.RequireName(name, "игрока"), cancellationToken);
    }

    public Task DeletePlayerAsync(int playerId, CancellationToken cancellationToken = default)
    {
        return _players.DeleteAsync(playerId, cancellationToken);
    }
}
