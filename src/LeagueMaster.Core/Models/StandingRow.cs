namespace LeagueMaster.Core.Models;

public sealed record StandingRow(
    int Position,
    int TeamId,
    string TeamName,
    int Played,
    int Wins,
    int Draws,
    int Losses,
    int Points);
