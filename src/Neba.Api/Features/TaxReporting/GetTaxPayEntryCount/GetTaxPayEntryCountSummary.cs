using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;

namespace Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;

internal sealed class GetTaxPayEntryCountSummary
    : Summary<GetTaxPayEntryCountEndpoint>
{
    public GetTaxPayEntryCountSummary()
    {
        Summary = "Gets a year's entry count.";
        Description = "Returns each tournament that ends in the year with its entries, and the total. An entry is one bowler in one squad; a Baker uses its paid check-ins in the Software. A tournament that has not finished, or has no count yet, is named and keeps the total from being final. Requires the Tax.ViewReadiness permission.";

        ExampleRequest = new GetTaxPayEntryCountRequest { Year = 2026 };

        Response(200, "Gets a year's entry count.",
            contentType: MediaTypeNames.Application.Json,
            example: new TaxPayEntryCountResponse
            {
                Year = 2026,
                TotalEntries = 96,
                IsFinal = true,
                Tournaments =
                [
                    new TaxPayTournamentEntryResponse
                    {
                        TournamentId = "01JSTX1234567890ABCDEFGHIJ",
                        Name = "NEBA Singles",
                        EndDate = new DateOnly(2026, 6, 14),
                        Type = "Singles",
                        Entries = 96,
                        Source = TaxPayEntrySourceValues.SquadScores
                    }
                ]
            });
        Response(400, "The year is not between 2000 and 2100.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tax.ViewReadiness permission.");
    }
}
