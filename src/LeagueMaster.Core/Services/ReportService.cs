using LeagueMaster.Core.Abstractions;
using LeagueMaster.Core.Models;

namespace LeagueMaster.Core.Services;

public sealed class ReportService
{
    private readonly IReportRepository _reports;

    public ReportService(IReportRepository reports)
    {
        _reports = reports;
    }

    public Task<IReadOnlyList<StandingRow>> GetStandingsAsync(int competitionId, CancellationToken cancellationToken = default)
    {
        return _reports.GetStandingsAsync(competitionId, cancellationToken);
    }

    public Task<MatchStatistics> GetMatchStatisticsAsync(int competitionId, CancellationToken cancellationToken = default)
    {
        return _reports.GetMatchStatisticsAsync(competitionId, cancellationToken);
    }
}
