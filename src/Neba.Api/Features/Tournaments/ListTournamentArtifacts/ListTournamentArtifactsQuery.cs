using ErrorOr;

using Neba.Api.Caching;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListTournamentArtifacts;

internal sealed record ListTournamentArtifactsQuery
    : ICachedQuery<ErrorOr<IReadOnlyCollection<TournamentArtifactDto>>>
{
    public required TournamentId TournamentId { get; init; }

    public CacheDescriptor Cache => CacheDescriptors.Tournaments.Artifacts(TournamentId);

    public TimeSpan Expiry => TimeSpan.FromHours(12);
}
