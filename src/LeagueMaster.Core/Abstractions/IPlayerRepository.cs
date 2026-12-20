using LeagueMaster.Core.Models;

namespace LeagueMaster.Core.Abstractions;

public interface IPlayerRepository
{
    Task<IReadOnlyList<Player>> GetByTeamAsync(int teamId, CancellationToken cancellationToken = default);

    Task<int> AddAsync(int teamId, string name, CancellationToken cancellationToken = default);

    Task UpdateAsync(int playerId, string name, CancellationToken cancellationToken = default);

    Task DeleteAsync(int playerId, CancellationToken cancellationToken = default);
}
