using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Series;

#pragma warning disable S1135 // The stop-gap must stay visible until it is removed.
// TODO: temporary. The only implementation reads the Software's database. Once the website records match play, implement
// this from the website's own tables and delete LegacyPlacementPlaySource.
#pragma warning restore S1135

/// <summary>Where the Placement Round gets a tournament's match play results.</summary>
internal interface IPlacementPlaySource
{
    /// <summary>
    /// Reads match play and qualifying blocks for the tournament. Data that cannot be read comes back as
    /// <see cref="PlacementPlay.Problem"/>, never as empty results.
    /// </summary>
    Task<PlacementPlay> ReadAsync(
        TournamentId tournamentId, IReadOnlyCollection<BowlerId> field, CancellationToken cancellationToken);
}
