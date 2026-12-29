using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Uploads;

using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Neba.Api.Features.Tournaments.UploadTournamentArtifactFile;

internal sealed class UploadTournamentArtifactFileSummary
    : Summary<UploadTournamentArtifactFileEndpoint>
{
    public UploadTournamentArtifactFileSummary()
    {
        Summary = "Uploads a file ahead of adding it as a tournament artifact.";
        Description = "An unused upload is removed later. Requires the Tournaments.UploadArtifacts permission.";

        Response<UploadedFileResponse>(200, "File uploaded.", contentType: MediaTypeNames.Application.Json);
        Response<ProblemDetails>(400, "File missing, wrong content type, or too large.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(401, "No valid bearer token provided.", contentType: MediaTypeNames.Application.ProblemJson);
        Response<ProblemDetails>(403, "Authenticated user does not have the Tournaments.UploadArtifacts permission.", contentType: MediaTypeNames.Application.ProblemJson);
    }
}
