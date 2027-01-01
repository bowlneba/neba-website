using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;

namespace Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;

internal sealed class GetBowlerYearlyEarningsSummary
    : Summary<GetBowlerYearlyEarningsEndpoint>
{
    public GetBowlerYearlyEarningsSummary()
    {
        Summary = "Gets a bowler's earnings for a year.";
        Description = "Returns each tournament prize, side prize, side prize fund win and Series payout that counts toward the bowler's earnings in the year. A known bowler with no earnings gets empty lists. Requires the Tax.ViewReadiness permission.";

        ExampleRequest = new GetBowlerYearlyEarningsRequest { Year = 2026, BowlerId = "01000000000000000000000001" };

        Response(200, "The bowler's earnings sources.",
            contentType: MediaTypeNames.Application.Json,
            example: new BowlerYearlyEarningsResponse
            {
                BowlerId = "01000000000000000000000001",
                BowlerName = "Sample, Pat",
                Year = 2026,
                CanTakeScholarship = false,
                TournamentEarnings =
                [
                    new TournamentEarningResponse
                    {
                        TournamentId = "01000000000000000000000002",
                        TournamentName = "Sample Open",
                        EndDate = new DateOnly(2026, 6, 7),
                        Place = 1,
                        Amount = 1200m,
                        IsScholarship = false
                    }
                ],
                SeriesPayoutEarnings =
                [
                    new SeriesPayoutEarningResponse
                    {
                        SeriesId = "01000000000000000000000003",
                        SeriesName = "Sample Series",
                        PayoutDate = new DateOnly(2026, 10, 4),
                        Position = 1,
                        Amount = 750m
                    }
                ],
                SidePrizeEarnings = [],
                SideFundEarnings = []
            });
        Response(400, "The year is out of range or the bowler ID is not a ULID.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
        Response(404, "No such bowler.");
    }
}