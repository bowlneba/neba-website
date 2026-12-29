using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListTournamentArtifacts;

internal sealed class ListTournamentArtifactsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListTournamentArtifactsQuery, ErrorOr<IReadOnlyCollection<TournamentArtifactDto>>>
{
    // Staff add files one at a time, so a tournament holds a handful. The list is public, so it still has a limit.
    private const int MaxArtifacts = 500;

    public async Task<ErrorOr<IReadOnlyCollection<TournamentArtifactDto>>> HandleAsync(
        ListTournamentArtifactsQuery query, CancellationToken cancellationToken)
    {
        if (!await appDbContext.Tournaments.AnyAsync(tournament => tournament.Id == query.TournamentId, cancellationToken))
        {
            return TournamentArtifactErrors.TournamentNotFound(query.TournamentId);
        }

        var artifacts = await appDbContext.TournamentArtifacts
            .AsNoTracking()
            .Where(artifact => artifact.TournamentId == query.TournamentId)
            .OrderByDescending(artifact => artifact.AddedAtUtc)
            .Take(MaxArtifacts)
            .ToListAsync(cancellationToken);

        IReadOnlyCollection<TournamentArtifactDto> result = [.. artifacts.Select(artifact => artifact.ToDto())];

        return result.ToErrorOr();
    }
}