using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.TournamentReports;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.SaveFinalsReport;

internal sealed class SaveFinalsReportEndpoint(
    Neba.Api.Messaging.ICommandHandler<SaveFinalsReportCommand, SavedFinalsReportDto> commandHandler)
    : Endpoint<SaveFinalsReportRequest, SavedReportResponse>
{
    public override void Configure()
    {
        Put("{id}/reports/{report}/saved-copy");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.PrintFinalsReports.PolicyName);
        PreProcessor<NoStorePreProcessor<SaveFinalsReportRequest>>();

        Description(description => description
            .WithName("SaveFinalsReport")
            .WithTags("Admin")
            // The request is all route values; a PUT would otherwise ask for a JSON body.
            .Accepts<SaveFinalsReportRequest>("*/*")
            .Produces<SavedReportResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError),
            clearDefaults: true);
    }

    public override async Task HandleAsync(SaveFinalsReportRequest req, CancellationToken ct)
    {
        // A recap sheet is never saved, so it has no saved copy to put.
        if (FinalsReport.FromSegment(req.Report) is not { IsSaved: true } report)
        {
            AddError(TournamentErrors.SavedFinalsReportNotFound.Description, TournamentErrors.SavedFinalsReportNotFound.Code);
            await Send.ErrorsAsync(StatusCodes.Status404NotFound, ct);

            // Stryker disable once Statement
            return;
        }

        var result = await commandHandler.HandleAsync(
            new SaveFinalsReportCommand { TournamentId = new TournamentId(req.TournamentId), Report = report }, ct);

        if (result.IsError)
        {
            foreach (var error in result.Errors)
            {
                AddError(error.Description, error.Code);
            }

            var status = result.FirstError.Type switch
            {
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                ErrorType.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status500InternalServerError
            };

            await Send.ErrorsAsync(status, ct);

            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(
            new SavedReportResponse
            {
                ArtifactId = result.Value.ArtifactId,
                SavedAtUtc = result.Value.SavedAtUtc,
                OutdatedAtUtc = result.Value.OutdatedAtUtc
            },
            ct);
    }
}