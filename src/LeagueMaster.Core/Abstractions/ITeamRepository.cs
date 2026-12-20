using LeagueMaster.Core.Models;

namespace LeagueMaster.Core.Abstractions;

public interface ITeamRepository
{
    Task<IReadOnlyList<Team>> FindAsync(string? nameSearch, CancellationToken cancellationToken = default);

    Task<int> AddAsync(string name, CancellationToken cancellationToken = default);

    Task RenameAsync(int teamId, string name, CancellationToken cancellationToken = default);

    Task DeleteAsync(int teamId, CancellationToken cancellationToken = default);
}
