using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Legacy.Tournaments.Stats;

// Checks the stored stats against what the season works out to now. Reads only. Deleted at sunset.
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
                if (request.SeasonYear < FirstSeasonYear)
                {
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["request"] = ["seasonYear must be 2026 or later."],
                    });
                }

                var comparison = http.RequestServices.GetRequiredService<SeasonStatsComparison>();
                var response = await comparison.CompareAsync(request.SeasonYear, http.RequestAborted);
                return response is null ? Results.NotFound() : Results.Ok(response);
            });
        }
    }
}

internal sealed record CompareSeasonStatsRequest(int SeasonYear);

internal sealed record StatDifference(BowlerId BowlerId, string Figure, string? Before, string? After);

internal sealed record CompareSeasonStatsResponse(
    bool Identical,
    DateTimeOffset? StoredAsOf,
    IReadOnlyDictionary<string, int> DifferenceCountByFigure,
    IReadOnlyList<StatDifference> StoredDifferences,
    IReadOnlyList<string> Stops,
    IReadOnlyList<string> PlacementDifferences,
    IReadOnlyList<CupAgainstPayout> CupAgainstSeriesPayouts,
    IReadOnlyList<int> UnmappedSoftwareBowlerIds);

internal sealed record CupAgainstPayout(BowlerId BowlerId, decimal CupEarnings, decimal SeriesPayouts);