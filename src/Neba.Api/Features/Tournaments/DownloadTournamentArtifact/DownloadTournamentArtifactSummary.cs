using System.Net.Mime;

using FastEndpoints;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.DownloadTournamentArtifact;

internal sealed class DownloadTournamentArtifactSummary
    : Summary<DownloadTournamentArtifactEndpoint>
{
    private const string ExampleId = "01JZ8K3M4N5P6Q7R8S9T0V1W2X";

    public DownloadTournamentArtifactSummary()
    {
        Summary = "Downloads one artifact's file.";
        Description = "A staff-only file needs Tournaments.ViewArtifacts and otherwise answers 404.";

        ExampleRequest = new DownloadTournamentArtifactRequest { TournamentId = ExampleId, ArtifactId = ExampleId };

        Response<byte[]>(200, "The file.", contentType: "application/octet-stream");
        Response<ProblemDetails>(400, "An ID is not a 26-character ULID.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(404, "The file was not found.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(429, "Too many requests.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}