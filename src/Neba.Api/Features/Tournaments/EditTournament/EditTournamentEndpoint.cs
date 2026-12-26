using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.EditTournament;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Security;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.EditTournament;

internal sealed class EditTournamentEndpoint(
        Messaging.ICommandHandler<EditTournamentCommand, EditTournamentResult> commandHandler)
    : Endpoint<EditTournamentRequest, EditTournamentResponse>
{
    private readonly Messaging.ICommandHandler<EditTournamentCommand, EditTournamentResult> _commandHandler = commandHandler;

    public override void Configure()
    {
        Put("{id}");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EditTournament.PolicyName);

        Description(description => description
            .WithName("EditTournament")
            .WithTags("Admin")
            .Produces<EditTournamentResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(EditTournamentRequest req, CancellationToken ct)
    {
        if (User.CallerUserId is not { } callerUserId)
        {
            await Send.UnauthorizedAsync(ct);

            // Stryker disable once Statement
            return;
        }

        var input = req.Tournament;

        var command = new EditTournamentCommand
        {
            TournamentId = new TournamentId(req.Id),
            Name = input.Name,
            TournamentType = TournamentType.FromName(input.TournamentType),
            StartDate = input.StartDate,
            EndDate = input.EndDate,
            StatsEligible = input.StatsEligible,
            EntryFee = input.EntryFee,
            NebaAddedMoney = input.NebaAddedMoney,
            BowlingCenterId = TournamentInputMapper.ToBowlingCenterId(input.BowlingCenterCertificationNumber),
            ExternalRegistrationUrl = input.ExternalRegistrationUrl,
            Logo = TournamentInputMapper.ToLogo(input.Logo),
            CallerUserId = callerUserId,
            PatternLengthCategory = TournamentInputMapper.ToPatternLengthCategory(input.PatternLengthCategory),
            PatternRatioCategory = TournamentInputMapper.ToPatternRatioCategory(input.PatternRatioCategory),
            PreviousTournamentId = TournamentInputMapper.ToPreviousTournamentId(input.PreviousTournamentId),
            KeepPatternCategories = req.KeepPatternCategories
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

            if (result.FirstError.Type == ErrorType.Forbidden)
            {
                await Send.ForbiddenAsync(ct);
                // Stryker disable once Statement
                return;
            }

            await TournamentMutationResultSender.SendConflictOrValidationErrorsAsync(
                result.FirstError, result.Errors, error => AddError(error), Send.ErrorsAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(new EditTournamentResponse { SideCutsDeleted = result.Value.SideCutsDeleted }, ct);
    }
}