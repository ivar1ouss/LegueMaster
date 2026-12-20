using System.Data;
using LeagueMaster.Core.Abstractions;
using LeagueMaster.Core.Exceptions;
using LeagueMaster.Core.Models;
using Microsoft.Data.SqlClient;
using static LeagueMaster.Data.SqlStore;

namespace LeagueMaster.Data;

public sealed class MatchRepository(ConnectionStringProvider connections) : IMatchRepository
{
    private const string MatchMissing = "Матч не найден.";
    private const string ParticipantMissing = "Обе команды должны быть зарегистрированы в турнире.";
    private readonly SqlStore _store = new(connections);

    public Task<IReadOnlyList<MatchInfo>> FindAsync(MatchFilter filter, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT m.id, c.id, c.name, h.id, h.name, a.id, a.name, m.scheduled_at, r.home_score, r.away_score
            FROM dbo.matches AS m
            JOIN dbo.competitions AS c ON c.id = m.competition_id
            JOIN dbo.teams AS h ON h.id = m.home_team_id
            JOIN dbo.teams AS a ON a.id = m.away_team_id
            LEFT JOIN dbo.match_results AS r ON r.match_id = m.id
            WHERE (@competitionId IS NULL OR m.competition_id = @competitionId)
              AND (@search IS NULL OR CHARINDEX(@search, h.name) > 0 OR CHARINDEX(@search, a.name) > 0)
            ORDER BY m.scheduled_at, m.id;
            """;
        return _store.ReadAsync(sql, row => new MatchInfo(row.GetInt32(0), row.GetInt32(1), row.GetString(2),
            row.GetInt32(3), row.GetString(4), row.GetInt32(5), row.GetString(6), row.GetDateTime(7),
            row.IsDBNull(8) ? null : row.GetInt32(8), row.IsDBNull(9) ? null : row.GetInt32(9)),
            cancellationToken, Int("@competitionId", filter.CompetitionId), Search(filter.TeamNameSearch));
    }

    public Task<int> AddAsync(MatchDraft draft, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO dbo.matches (competition_id, home_team_id, away_team_id, scheduled_at)
            OUTPUT INSERTED.id VALUES (@competitionId, @homeTeamId, @awayTeamId, @scheduledAt);
            """;
        return WriteAsync(async (connection, transaction) =>
        {
            await LockCompetitionAsync(connection, transaction, draft.CompetitionId, cancellationToken);
            await RequireParticipantsAsync(connection, transaction, draft, cancellationToken);
            using var command = Command(connection, transaction, sql, DraftParameters(draft));
            return (int)(await command.ExecuteScalarAsync(cancellationToken))!;
        }, cancellationToken, ParticipantMissing);
    }

    public Task UpdateAsync(int matchId, MatchDraft draft, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE dbo.matches
            SET competition_id = @competitionId, home_team_id = @homeTeamId,
                away_team_id = @awayTeamId, scheduled_at = @scheduledAt
            WHERE id = @matchId;
            """;
        return ChangeMatchAsync(matchId, draft.CompetitionId, async (connection, transaction, match) =>
        {
            await RequireParticipantsAsync(connection, transaction, draft, cancellationToken);
            using var command = Command(connection, transaction, sql, DraftParameters(draft));
            command.Parameters.Add(Int("@matchId", matchId));
            await RequireChangeAsync(command, MatchMissing, cancellationToken);

            var previous = match.Draft;
            var participantsChanged = previous.CompetitionId != draft.CompetitionId
                || previous.HomeTeamId != draft.HomeTeamId || previous.AwayTeamId != draft.AwayTeamId;
            if (match.IsPlayed && participantsChanged)
            {
                await RecalculateAsync(connection, transaction, previous, cancellationToken);
                await RecalculateAsync(connection, transaction, draft, cancellationToken);
            }
        }, cancellationToken);
    }

    public Task DeleteAsync(int matchId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DELETE FROM dbo.match_results WHERE match_id = @matchId;
            DELETE FROM dbo.matches WHERE id = @matchId;
            SELECT @@ROWCOUNT;
            """;
        return ChangeMatchAsync(matchId, null, async (connection, transaction, match) =>
        {
            using var command = Command(connection, transaction, sql, Int("@matchId", matchId));
            if (await command.ExecuteScalarAsync(cancellationToken) is not 1)
            {
                throw new BusinessRuleException(MatchMissing);
            }

            if (match.IsPlayed)
            {
                await RecalculateAsync(connection, transaction, match.Draft, cancellationToken);
            }
        }, cancellationToken);
    }

    public Task SaveResultAsync(MatchResult result, CancellationToken cancellationToken = default)
    {
        if (result.HomeScore < 0 || result.AwayScore < 0)
        {
            throw new BusinessRuleException("Счёт не может быть отрицательным.");
        }

        const string sql = """
            UPDATE dbo.match_results SET home_score = @homeScore, away_score = @awayScore
            WHERE match_id = @matchId;
            IF @@ROWCOUNT = 0
                INSERT INTO dbo.match_results (match_id, home_score, away_score)
                VALUES (@matchId, @homeScore, @awayScore);
            """;
        return ChangeMatchAsync(result.MatchId, null, async (connection, transaction, match) =>
        {
            await RequireParticipantsAsync(connection, transaction, match.Draft, cancellationToken);
            using var command = Command(connection, transaction, sql, Int("@matchId", result.MatchId),
                Int("@homeScore", result.HomeScore), Int("@awayScore", result.AwayScore));
            await command.ExecuteNonQueryAsync(cancellationToken);
            await RecalculateAsync(connection, transaction, match.Draft, cancellationToken);
        }, cancellationToken);
    }

    private Task<T> WriteAsync<T>(Func<SqlConnection, SqlTransaction, Task<T>> operation,
        CancellationToken cancellationToken, string referenceError)
    {
        return _store.RunAsync(connection => InTransactionAsync(connection, transaction => operation(connection, transaction), cancellationToken),
            cancellationToken, referenceError);
    }

    private Task ChangeMatchAsync(int matchId, int? targetCompetitionId,
        Func<SqlConnection, SqlTransaction, StoredMatch, Task> change, CancellationToken cancellationToken)
    {
        return _store.RunAsync(async connection =>
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var competitionId = await FindCompetitionIdAsync(connection, matchId, cancellationToken);
                var changed = await InTransactionAsync(connection, async transaction =>
                {
                    var targetId = targetCompetitionId ?? competitionId;
                    if (!await LockForMatchAsync(connection, transaction, Math.Min(competitionId, targetId), competitionId, cancellationToken))
                    {
                        return false;
                    }

                    if (targetId != competitionId && !await LockForMatchAsync(connection, transaction,
                        Math.Max(competitionId, targetId), competitionId, cancellationToken))
                    {
                        return false;
                    }

                    var match = await ReadMatchAsync(connection, transaction, matchId, competitionId, cancellationToken);
                    if (match is null)
                    {
                        return false;
                    }

                    await change(connection, transaction, match);
                    return true;
                }, cancellationToken);

                if (changed)
                {
                    return true;
                }
            }
        }, cancellationToken, ParticipantMissing);
    }

    private static async Task<bool> LockForMatchAsync(SqlConnection connection, SqlTransaction transaction,
        int lockId, int originalCompetitionId, CancellationToken cancellationToken)
    {
        if (lockId == originalCompetitionId)
        {
            return await TryLockCompetitionAsync(connection, transaction, lockId, cancellationToken);
        }

        await LockCompetitionAsync(connection, transaction, lockId, cancellationToken);
        return true;
    }

    private static async Task<int> FindCompetitionIdAsync(SqlConnection connection, int matchId,
        CancellationToken cancellationToken)
    {
        const string sql = "SELECT competition_id FROM dbo.matches WHERE id = @matchId;";
        using var command = Command(connection, null, sql, Int("@matchId", matchId));
        return await command.ExecuteScalarAsync(cancellationToken) is int competitionId
            ? competitionId
            : throw new BusinessRuleException(MatchMissing);
    }

    private static async Task<StoredMatch?> ReadMatchAsync(SqlConnection connection, SqlTransaction transaction,
        int matchId, int competitionId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT m.home_team_id, m.away_team_id, m.scheduled_at, r.match_id
            FROM dbo.matches AS m
            LEFT JOIN dbo.match_results AS r ON r.match_id = m.id
            WHERE m.id = @matchId AND m.competition_id = @competitionId;
            """;
        using var command = Command(connection, transaction, sql, Int("@matchId", matchId),
            Int("@competitionId", competitionId));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var draft = new MatchDraft(competitionId, reader.GetInt32(0), reader.GetInt32(1), reader.GetDateTime(2));
        return new StoredMatch(draft, !reader.IsDBNull(3));
    }

    private static async Task RequireParticipantsAsync(SqlConnection connection, SqlTransaction transaction,
        MatchDraft draft, CancellationToken cancellationToken)
    {
        if (draft.HomeTeamId == draft.AwayTeamId)
        {
            throw new BusinessRuleException("Команда не может играть против самой себя.");
        }

        const string sql = """
            SELECT COUNT(*) FROM dbo.competition_teams
            WHERE competition_id = @competitionId AND team_id IN (@homeTeamId, @awayTeamId);
            """;
        using var command = Command(connection, transaction, sql, ParticipantParameters(draft));
        if ((int)(await command.ExecuteScalarAsync(cancellationToken))! != 2)
        {
            throw new BusinessRuleException(ParticipantMissing);
        }
    }

    private static async Task RecalculateAsync(SqlConnection connection, SqlTransaction transaction,
        MatchDraft draft, CancellationToken cancellationToken)
    {
        const string sql = """
            WITH team_scores AS (
                SELECT m.home_team_id AS team_id, r.home_score AS scored, r.away_score AS conceded
                FROM dbo.matches AS m
                JOIN dbo.match_results AS r ON r.match_id = m.id
                WHERE m.competition_id = @competitionId AND m.home_team_id IN (@homeTeamId, @awayTeamId)
                UNION ALL
                SELECT m.away_team_id, r.away_score, r.home_score
                FROM dbo.matches AS m
                JOIN dbo.match_results AS r ON r.match_id = m.id
                WHERE m.competition_id = @competitionId AND m.away_team_id IN (@homeTeamId, @awayTeamId)
            ), totals AS (
                SELECT team_id, COUNT(*) AS played,
                       SUM(CASE WHEN scored > conceded THEN 1 ELSE 0 END) AS wins,
                       SUM(CASE WHEN scored = conceded THEN 1 ELSE 0 END) AS draws,
                       SUM(CASE WHEN scored < conceded THEN 1 ELSE 0 END) AS losses
                FROM team_scores
                GROUP BY team_id
            )
            UPDATE ct SET played = COALESCE(t.played, 0), wins = COALESCE(t.wins, 0),
                          draws = COALESCE(t.draws, 0), losses = COALESCE(t.losses, 0),
                          points = COALESCE(t.wins * 3 + t.draws, 0)
            FROM dbo.competition_teams AS ct
            LEFT JOIN totals AS t ON t.team_id = ct.team_id
            WHERE ct.competition_id = @competitionId AND ct.team_id IN (@homeTeamId, @awayTeamId);
            SELECT @@ROWCOUNT;
            """;
        using var command = Command(connection, transaction, sql, ParticipantParameters(draft));
        if ((int)(await command.ExecuteScalarAsync(cancellationToken))! != 2)
        {
            throw new BusinessRuleException(ParticipantMissing);
        }
    }

    private static SqlParameter[] ParticipantParameters(MatchDraft draft) =>
        [Int("@competitionId", draft.CompetitionId), Int("@homeTeamId", draft.HomeTeamId), Int("@awayTeamId", draft.AwayTeamId)];

    private static SqlParameter[] DraftParameters(MatchDraft draft) =>
        [.. ParticipantParameters(draft), new SqlParameter("@scheduledAt", SqlDbType.DateTime2)
        {
            Scale = 0,
            Value = draft.ScheduledAt
        }];

    private sealed record StoredMatch(MatchDraft Draft, bool IsPlayed);
}
