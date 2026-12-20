namespace LeagueMaster.Core.Models;

public sealed record Participant(
    int CompetitionId,
    int TeamId,
    string TeamName,
    int Played,
    int Wins,
    int Draws,
    int Losses,
    int Points);
