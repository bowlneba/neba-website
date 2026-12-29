using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Tournaments.TournamentArtifacts;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.ListTournamentArtifacts;

internal sealed class ListTournamentArtifactsSummary
    : Summary<ListTournamentArtifactsEndpoint>
{
    private const string ExampleId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    public ListTournamentArtifactsSummary()
    {
        Summary = "Lists a tournament's artifacts, newest first.";
        Description = "Staff-only files need Tournaments.ViewArtifacts.";

        ExampleRequest = new ListTournamentArtifactsRequest { TournamentId = ExampleId };

        Response<CollectionResponse<TournamentArtifactResponse>>(200, "The tournament's artifacts.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<TournamentArtifactResponse>
            {
                Items =
                [
                    new TournamentArtifactResponse
                    {
                        Id = ExampleId,
                        Name = "Final standings",
                        Category = ArtifactCategoryNames.Results,
                        Audience = ArtifactAudienceNames.Public,
                        ContentType = MediaTypeNames.Application.Pdf,
                        SizeInBytes = 319_488,
                        AddedAtUtc = new DateTimeOffset(2027, 1, 10, 1, 0, 0, TimeSpan.Zero)
                    }
                ]
            });
        Response<ProblemDetails>(400, "The tournament ID is not a 26-character ULID.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The tournament was not found.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(429, "Too many requests.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
