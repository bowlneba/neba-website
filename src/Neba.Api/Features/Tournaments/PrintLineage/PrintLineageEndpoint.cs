using System.Net.Mime;

using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.PrintLineage;

internal sealed class PrintLineageEndpoint(IQueryHandler<PrintLineageQuery, ErrorOr<LineageFileDto>> queryHandler)
    : Endpoint<PrintLineageRequest>
{
    public override void Configure()
    {
        Get("{tournamentId}/lineage/pdf");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManageLineage.PolicyName);
        PreProcessor<NoStorePreProcessor<PrintLineageRequest>>();

        Description(description => description
            .WithName("PrintLineage")
            .WithTags("Admin")
            .Produces<byte[]>(StatusCodes.Status200OK, MediaTypeNames.Application.Pdf)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(PrintLineageRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new PrintLineageQuery
            {
                TournamentId = new TournamentId(req.TournamentId),
                IncludeSquads = req.IncludeSquads ?? false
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
