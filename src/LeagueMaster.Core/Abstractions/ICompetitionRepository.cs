using LeagueMaster.Core.Models;

namespace LeagueMaster.Core.Abstractions;

public interface ICompetitionRepository
{
    Task<IReadOnlyList<Competition>> FindAsync(string? nameSearch, CancellationToken cancellationToken = default);

    Task<int> AddAsync(string name, CancellationToken cancellationToken = default);

    Task RenameAsync(int competitionId, string name, CancellationToken cancellationToken = default);

    Task DeleteAsync(int competitionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Participant>> GetParticipantsAsync(int competitionId, CancellationToken cancellationToken = default);

    Task RegisterTeamAsync(int competitionId, int teamId, CancellationToken cancellationToken = default);

    Task UnregisterTeamAsync(int competitionId, int teamId, CancellationToken cancellationToken = default);
}
