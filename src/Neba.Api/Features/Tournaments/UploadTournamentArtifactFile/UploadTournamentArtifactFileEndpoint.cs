using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Contracts.Uploads;
using Neba.Api.Storage;
using Neba.Api.Uploads;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.UploadTournamentArtifactFile;

internal sealed class UploadTournamentArtifactFileEndpoint(IUploadStagingService stagingService, IFileStorageService fileStorageService)
    : Endpoint<UploadTournamentArtifactFileRequest, UploadedFileResponse>
{
    public override void Configure()
    {
        Post("artifacts/files");
        Group<TournamentsEndpointGroup>();
        AllowFileUploads();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.UploadTournamentArtifacts.PolicyName);
        PreProcessor<NoStorePreProcessor<UploadTournamentArtifactFileRequest>>();

        Description(description => description
            .WithName("UploadTournamentArtifactFile")
            .WithTags("Admin")
            .Produces<UploadedFileResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(UploadTournamentArtifactFileRequest req, CancellationToken ct)
    {
        var file = await stagingService.StageUploadAsync(
            req.File, TournamentArtifactFiles.Container, TournamentArtifactFiles.Folder, null, ct);

        // The shared upload response, so the website's FileUpload control works unchanged.
        // Stryker disable once Statement
        await Send.OkAsync(new UploadedFileResponse
        {
            Container = file.Container,
            Path = file.Path,
            FileName = req.File.FileName,
            ContentType = file.ContentType,
            SizeInBytes = file.SizeInBytes,
            Url = fileStorageService.GetBlobUri(file.Container, file.Path)
        }, ct);
    }
}
