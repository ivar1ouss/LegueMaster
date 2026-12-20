using LeagueMaster.Core.Models;

namespace LeagueMaster.Core.Abstractions;

public interface IReportRepository
{
    Task<IReadOnlyList<StandingRow>> GetStandingsAsync(int competitionId, CancellationToken cancellationToken = default);

    Task<MatchStatistics> GetMatchStatisticsAsync(int competitionId, CancellationToken cancellationToken = default);
}
