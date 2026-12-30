using System.Net.Mime;

using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.PrintFinalsReport;

internal sealed class PrintFinalsReportEndpoint(
    IQueryHandler<PrintFinalsReportQuery, ErrorOr<FinalsReportFileDto>> queryHandler)
    : Endpoint<PrintFinalsReportRequest>
{
    public override void Configure()
    {
        Get("{id}/reports/{report}");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.PrintFinalsReports.PolicyName);
        PreProcessor<NoStorePreProcessor<PrintFinalsReportRequest>>();

        Description(description => description
            .WithName("PrintFinalsReport")
            .WithTags("Admin")
            .Produces<byte[]>(StatusCodes.Status200OK, MediaTypeNames.Application.Pdf)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(PrintFinalsReportRequest req, CancellationToken ct)
    {
        if (FinalsReport.FromSegment(req.Report) is not { } report)
        {
            AddError(TournamentErrors.FinalsReportNotFound.Description, TournamentErrors.FinalsReportNotFound.Code);
            await Send.ErrorsAsync(StatusCodes.Status404NotFound, ct);

            // Stryker disable once Statement
            return;
        }

        var result = await queryHandler.HandleAsync(
            new PrintFinalsReportQuery
            {
                TournamentId = new TournamentId(req.TournamentId),
                Report = report,
                Round = req.Round,
                IncludeUndetermined = req.IncludeUndetermined ?? true
            },
            ct);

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
        await Send.BytesAsync(
            result.Value.Content,
            fileName: result.Value.FileName,
            contentType: MediaTypeNames.Application.Pdf,
            cancellation: ct);
    }
}