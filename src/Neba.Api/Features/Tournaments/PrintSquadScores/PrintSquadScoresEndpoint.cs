using System.Net.Mime;

using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.PrintSquadScores;

internal sealed class PrintSquadScoresEndpoint(
    IQueryHandler<PrintSquadScoresQuery, ErrorOr<SquadScoreSheetFileDto>> queryHandler)
    : Endpoint<PrintSquadScoresRequest>
{
    public override void Configure()
    {
        Get("{id}/squads/{squadId}/score-sheet");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewScores.PolicyName);
        PreProcessor<NoStorePreProcessor<PrintSquadScoresRequest>>();

        Description(description => description
            .WithName("PrintSquadScores")
            .WithTags("Admin")
            .Produces<byte[]>(StatusCodes.Status200OK, MediaTypeNames.Application.Pdf)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(PrintSquadScoresRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new PrintSquadScoresQuery
            {
                TournamentId = new TournamentId(req.TournamentId),
                SquadId = new SquadId(req.SquadId)
            },
            ct);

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
        await Send.BytesAsync(
            result.Value.Content,
            fileName: result.Value.FileName,
            contentType: MediaTypeNames.Application.Pdf,
            cancellation: ct);
    }
}
