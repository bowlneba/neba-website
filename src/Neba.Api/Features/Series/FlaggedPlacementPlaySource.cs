using Microsoft.FeatureManagement;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Series;

/// <summary>Reads the Placement Round from the Software or the website, as the flag says.</summary>
internal sealed class FlaggedPlacementPlaySource(
    [FromKeyedServices("software")] IPlacementPlaySource softwareSource,
    WebsitePlacementPlaySource websiteSource,
    IFeatureManager features)
    : IPlacementPlaySource
{
    public async Task<PlacementPlay> ReadAsync(
        TournamentId tournamentId, IReadOnlyCollection<BowlerId> field, CancellationToken cancellationToken)
    {
        if (!await features.IsEnabledAsync("StatsFromWebsite_PlacementPlay"))
        {
            return await softwareSource.ReadAsync(tournamentId, field, cancellationToken);
        }

        var website = await websiteSource.ReadAsync(tournamentId, field, cancellationToken);
        if (website.Problem is not null)
        {
            return website;
        }

        // A Software read that fails says nothing about the website.
        var old = await softwareSource.ReadAsync(tournamentId, field, cancellationToken);
        var isShort = old.Problem is null
            && (old.MatchPlay.Any(o => !website.MatchPlay.TryGetValue(o.Key, out var finish) || finish.Round != o.Value.Round)
                || !old.Blocks.Keys.All(website.Blocks.ContainsKey));

        return isShort
            ? PlacementPlay.Unavailable("The website's match play or squad scores do not match the management software.")
            : website;
    }
}
