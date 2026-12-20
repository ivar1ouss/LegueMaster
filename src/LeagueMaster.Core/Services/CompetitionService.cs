using LeagueMaster.Core.Abstractions;
using LeagueMaster.Core.Exceptions;
using LeagueMaster.Core.Models;

namespace LeagueMaster.Core.Services;

public sealed class CompetitionService
{
    private readonly ICompetitionRepository _competitions;

    public CompetitionService(ICompetitionRepository competitions)
    {
        _competitions = competitions;
    }

    public Task<IReadOnlyList<Competition>> FindAsync(string? nameSearch, CancellationToken cancellationToken = default)
    {
        return _competitions.FindAsync(NormalizeSearch(nameSearch), cancellationToken);
    }

    public Task<int> AddAsync(string? name, CancellationToken cancellationToken = default)
    {
        return _competitions.AddAsync(RequireName(name, "турнира"), cancellationToken);
    }

    public Task RenameAsync(int competitionId, string? name, CancellationToken cancellationToken = default)
    {
        return _competitions.RenameAsync(competitionId, RequireName(name, "турнира"), cancellationToken);
    }

    public Task DeleteAsync(int competitionId, CancellationToken cancellationToken = default)
    {
        return _competitions.DeleteAsync(competitionId, cancellationToken);
    }

    public Task<IReadOnlyList<Participant>> GetParticipantsAsync(int competitionId, CancellationToken cancellationToken = default)
    {
        return _competitions.GetParticipantsAsync(competitionId, cancellationToken);
    }

    public Task RegisterTeamAsync(int competitionId, int teamId, CancellationToken cancellationToken = default)
    {
        return _competitions.RegisterTeamAsync(competitionId, teamId, cancellationToken);
    }

    public Task UnregisterTeamAsync(int competitionId, int teamId, CancellationToken cancellationToken = default)
    {
        return _competitions.UnregisterTeamAsync(competitionId, teamId, cancellationToken);
    }

    internal static string RequireName(string? name, string subject)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new BusinessRuleException($"Укажите название {subject}.");
        }

        if (trimmed.Length > 100)
        {
            throw new BusinessRuleException($"Название {subject} не должно быть длиннее 100 символов.");
        }

        return trimmed;
    }

    internal static string? NormalizeSearch(string? search)
    {
        var trimmed = search?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
