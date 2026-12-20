namespace LeagueMaster.Core.Models;

public sealed record MatchDraft(int CompetitionId, int HomeTeamId, int AwayTeamId, DateTime ScheduledAt);
