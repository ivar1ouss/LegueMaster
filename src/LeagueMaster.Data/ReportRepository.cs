using LeagueMaster.Core.Abstractions;
using LeagueMaster.Core.Models;
using static LeagueMaster.Data.SqlStore;

namespace LeagueMaster.Data;

public sealed class ReportRepository(ConnectionStringProvider connections) : IReportRepository
{
    private readonly SqlStore _store = new(connections);

    public Task<IReadOnlyList<StandingRow>> GetStandingsAsync(int competitionId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT ROW_NUMBER() OVER (ORDER BY ct.points DESC, t.name, t.id),
                   t.id, t.name, ct.played, ct.wins, ct.draws, ct.losses, ct.points
            FROM dbo.competition_teams AS ct
            JOIN dbo.teams AS t ON t.id = ct.team_id
            WHERE ct.competition_id = @competitionId
            ORDER BY ct.points DESC, t.name, t.id;
            """;
        return _store.ReadAsync(sql, row => new StandingRow(checked((int)row.GetInt64(0)), row.GetInt32(1),
            row.GetString(2), row.GetInt32(3), row.GetInt32(4), row.GetInt32(5), row.GetInt32(6), row.GetInt32(7)),
            cancellationToken, Int("@competitionId", competitionId));
    }

    public async Task<MatchStatistics> GetMatchStatisticsAsync(int competitionId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT COUNT(*), COUNT(r.match_id), COUNT(*) - COUNT(r.match_id)
            FROM dbo.matches AS m
            LEFT JOIN dbo.match_results AS r ON r.match_id = m.id
            WHERE m.competition_id = @competitionId;
            """;
        var rows = await _store.ReadAsync(sql, row => new MatchStatistics(row.GetInt32(0), row.GetInt32(1), row.GetInt32(2)),
            cancellationToken, Int("@competitionId", competitionId));
        return rows[0];
    }
}
