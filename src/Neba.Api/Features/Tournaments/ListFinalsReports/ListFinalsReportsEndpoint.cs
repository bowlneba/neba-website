using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Tournaments.TournamentReports;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.ListFinalsReports;

internal sealed class ListFinalsReportsEndpoint(
    IQueryHandler<ListFinalsReportsQuery, ErrorOr<IReadOnlyCollection<FinalsReportDto>>> queryHandler)
    : Endpoint<ListFinalsReportsRequest, CollectionResponse<TournamentReportResponse>>
{
    public override void Configure()
    {
        Get("{id}/reports");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.PrintFinalsReports.PolicyName);
        PreProcessor<NoStorePreProcessor<ListFinalsReportsRequest>>();

        Description(description => description
            .WithName("ListFinalsReports")
            .WithTags("Admin")
            .Produces<CollectionResponse<TournamentReportResponse>>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(ListFinalsReportsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListFinalsReportsQuery { TournamentId = new TournamentId(req.TournamentId) }, ct);

        if (result.IsError)
        {
            foreach (var error in result.Errors)
            {
                AddError(error.Description, error.Code);
            }

            await Send.ErrorsAsync(
                result.FirstError.Type == ErrorType.NotFound
                    ? StatusCodes.Status404NotFound
                    : StatusCodes.Status500InternalServerError,
                ct);

            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(
            new CollectionResponse<TournamentReportResponse>
            {
                Items = [.. result.Value.Select(ToResponse)]
            },
            ct);
    }

    private static TournamentReportResponse ToResponse(FinalsReportDto report)
        => new()
        {
            Report = report.Report,
            Name = report.Name,
            Description = report.Description,
            Version = report.Version,
            CannotPrintReason = report.CannotPrintReason,
            Warnings = report.Warnings,
            CanSave = report.CanSave,
            SaveNote = report.SaveNote,
            SavedCopy = report.SavedCopy is { } saved
                ? new SavedReportResponse
                {
                    ArtifactId = saved.ArtifactId,
                    SavedAtUtc = saved.SavedAtUtc,
                    OutdatedAtUtc = saved.OutdatedAtUtc
                }
                : null,
            Rounds =
            [
                .. report.Rounds.Select(round => new ReportRoundResponse
                {
                    Size = round.Size,
                    Name = round.Name,
                    SheetCount = round.SheetCount,
                    UndeterminedCount = round.UndeterminedCount
                })
            ]
        };
}
