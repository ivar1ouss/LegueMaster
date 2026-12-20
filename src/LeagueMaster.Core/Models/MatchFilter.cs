namespace LeagueMaster.Core.Models;

public sealed record MatchFilter(int? CompetitionId = null, string? TeamNameSearch = null);
