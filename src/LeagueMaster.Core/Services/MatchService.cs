using LeagueMaster.Core.Abstractions;
using LeagueMaster.Core.Exceptions;
using LeagueMaster.Core.Models;

namespace LeagueMaster.Core.Services;

public sealed class MatchService
{
    private readonly IMatchRepository _matches;

    public MatchService(IMatchRepository matches)
    {
        _matches = matches;
    }

    public Task<IReadOnlyList<MatchInfo>> FindAsync(MatchFilter filter, CancellationToken cancellationToken = default)
    {
        var normalized = filter with { TeamNameSearch = CompetitionService.NormalizeSearch(filter.TeamNameSearch) };
        return _matches.FindAsync(normalized, cancellationToken);
    }

    public Task<int> AddAsync(MatchDraft draft, CancellationToken cancellationToken = default)
    {
        EnsureValid(draft);
        return _matches.AddAsync(draft, cancellationToken);
    }

    public Task UpdateAsync(int matchId, MatchDraft draft, CancellationToken cancellationToken = default)
    {
        EnsureValid(draft);
        return _matches.UpdateAsync(matchId, draft, cancellationToken);
    }

    public Task DeleteAsync(int matchId, CancellationToken cancellationToken = default)
    {
        return _matches.DeleteAsync(matchId, cancellationToken);
    }

    public Task SaveResultAsync(MatchResult result, CancellationToken cancellationToken = default)
    {
        if (result.HomeScore < 0 || result.AwayScore < 0)
        {
            throw new BusinessRuleException("Счёт не может быть отрицательным.");
        }

        return _matches.SaveResultAsync(result, cancellationToken);
    }

    private static void EnsureValid(MatchDraft draft)
    {
        if (draft.HomeTeamId == draft.AwayTeamId)
        {
            throw new BusinessRuleException("Команда не может играть против самой себя.");
        }
    }
}
