using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Stats.Calculation;

namespace Neba.Api.Legacy.Tournaments.Stats;

// Proof before a stats source is switched to the website. Reads only. Deleted at sunset.
internal static class CompareSeasonStatsEndpoint
{
    private const int FirstSeasonYear = 2026;

    extension(IEndpointRouteBuilder app)
    {
        public void MapCompareSeasonStats()
        {
            // Services come from the request, so other /legacy tests need no new registrations.
            app.MapPost("/tournaments/stats/compare", async (CompareSeasonStatsRequest request, HttpContext http) =>
            {
                var names = request.Switch ?? [];
                var known = Enum.GetNames<StatsSources>();
                if (request.SeasonYear < FirstSeasonYear || names.Any(name => !known.Contains(name)))
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["request"] = ["seasonYear must be 2026 or later, and switch must name stats sources."],
                    });
                }

                var comparison = http.RequestServices.GetRequiredService<SeasonStatsComparison>();
                var response = await comparison.CompareAsync(request.SeasonYear, names, http.RequestAborted);
                return response is null ? Results.NotFound() : Results.Ok(response);
            });
        }
    }
}

internal sealed record CompareSeasonStatsRequest(int SeasonYear, IReadOnlyList<string>? Switch);

internal sealed record StatDifference(BowlerId BowlerId, string Figure, string? Before, string? After);

internal sealed record CompareSeasonStatsResponse(
    bool Identical,
    DateTimeOffset? StoredAsOf,
    string Live,
    string Candidate,
    IReadOnlyDictionary<string, int> DifferenceCountByFigure,
    IReadOnlyList<StatDifference> StoredDifferences,
    IReadOnlyList<StatDifference> SwitchDifferences,
    IReadOnlyList<string> Stops,
    IReadOnlyList<string> PlacementDifferences,
    IReadOnlyList<CupAgainstPayout> CupAgainstSeriesPayouts,
    int SideCutRows,
    IReadOnlyList<int> UnmappedSoftwareBowlerIds);

internal sealed record CupAgainstPayout(BowlerId BowlerId, decimal CupEarnings, decimal SeriesPayouts);
