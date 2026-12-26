using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.SideCuts.ListSideCuts;

namespace Neba.Api.Features.Tournaments.ListSideCuts;

internal sealed class ListSideCutsSummary
    : Summary<ListSideCutsEndpoint>
{
    public ListSideCutsSummary()
    {
        Summary = "Lists the side cuts.";
        Description = "Lists the side cuts a tournament can have and the kinds of bowler they tell apart. Requires the "
                      + "Tournaments.SetSideCuts permission.";

        Response<ListSideCutsResponse>(200, "The side cuts.",
            contentType: MediaTypeNames.Application.Json,
            example: new ListSideCutsResponse
            {
                SideCuts =
                [
                    new SideCutResponse
                    {
                        Id = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E",
                        Name = "Senior",
                        Color = "#0000FF",
                        DisplayOrder = 3
                    }
                ],
                Profiles =
                [
                    new SideCutProfileResponse
                    {
                        Gender = null,
                        MinimumAge = 50,
                        MaximumAge = null,
                        SideCutIds = ["01J7ZK8X6ZQJ8V3F8N9T9C9R2E"]
                    }
                ]
            });
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tournaments.SetSideCuts permission.");
    }
}