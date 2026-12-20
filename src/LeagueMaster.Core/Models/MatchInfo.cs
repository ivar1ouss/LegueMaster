namespace LeagueMaster.Core.Models;

public sealed record MatchInfo(
    int Id,
    int CompetitionId,
    string CompetitionName,
    int HomeTeamId,
    string HomeTeamName,
    int AwayTeamId,
    string AwayTeamName,
    DateTime ScheduledAt,
    int? HomeScore,
    int? AwayScore)
{
    public bool IsPlayed => HomeScore.HasValue && AwayScore.HasValue;

    public string ScoreText => IsPlayed ? $"{HomeScore}:{AwayScore}" : "—";
}
