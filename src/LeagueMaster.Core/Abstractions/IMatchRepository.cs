using LeagueMaster.Core.Models;

namespace LeagueMaster.Core.Abstractions;

public interface IMatchRepository
{
    Task<IReadOnlyList<MatchInfo>> FindAsync(MatchFilter filter, CancellationToken cancellationToken = default);

    Task<int> AddAsync(MatchDraft draft, CancellationToken cancellationToken = default);

    Task UpdateAsync(int matchId, MatchDraft draft, CancellationToken cancellationToken = default);

    Task DeleteAsync(int matchId, CancellationToken cancellationToken = default);

    Task SaveResultAsync(MatchResult result, CancellationToken cancellationToken = default);
}
