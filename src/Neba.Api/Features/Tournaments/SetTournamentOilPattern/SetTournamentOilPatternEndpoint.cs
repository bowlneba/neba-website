using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.SetTournamentOilPattern;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.SetTournamentOilPattern;

internal sealed class SetTournamentOilPatternEndpoint(Messaging.ICommandHandler<SetTournamentOilPatternCommand, Updated> commandHandler)
    : Endpoint<SetTournamentOilPatternRequest>
{
    private readonly Messaging.ICommandHandler<SetTournamentOilPatternCommand, Updated> _commandHandler = commandHandler;

    public override void Configure()
    {
        Put("{id}/oil-pattern");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.SetLanePattern.PolicyName);

        Description(description => description
            .WithName("SetTournamentOilPattern")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(SetTournamentOilPatternRequest req, CancellationToken ct)
    {
        var command = new SetTournamentOilPatternCommand
        {
            TournamentId = new TournamentId(req.Id),
            OilPatternId = new OilPatternId(req.Pattern.OilPatternId),
            RevealDateTime = req.Pattern.RevealDateTime
        };

        var result = await _commandHandler.HandleAsync(command, ct);

        if (result.IsError)
        {
            if (result.FirstError.Type == ErrorType.NotFound)
            {
                await Send.NotFoundAsync(ct);
                // Stryker disable once Statement
                return;
            }

            await TournamentMutationResultSender.SendConflictOrValidationErrorsAsync(
                result.FirstError, result.Errors, error => AddError(error), Send.ErrorsAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}