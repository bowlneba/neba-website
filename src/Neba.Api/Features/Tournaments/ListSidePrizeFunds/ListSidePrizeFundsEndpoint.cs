using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.ListSidePrizeFunds;

internal sealed class ListSidePrizeFundsEndpoint(Messaging.IQueryHandler<ListSidePrizeFundsQuery, ErrorOr<SidePrizeFundsDto>> queryHandler)
    : Endpoint<ListSidePrizeFundsRequest, SidePrizeFundsResponse>
{
    public override void Configure()
    {
        Get("{tournamentId}/side-prize-funds");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManageSideFunds.PolicyName);
        PreProcessor<NoStorePreProcessor<ListSidePrizeFundsRequest>>();

        Description(description => description
            .WithName("ListSidePrizeFunds")
            .WithTags("Admin")
            .Produces<SidePrizeFundsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(ListSidePrizeFundsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new ListSidePrizeFundsQuery { TournamentId = new TournamentId(req.TournamentId) }, ct);

        if (result.IsError)
        {
            await SidePrizeFundResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(ToResponse(result.Value), ct);
    }

    private static SidePrizeFundsResponse ToResponse(SidePrizeFundsDto funds)
        => new()
        {
            CanSaveWinners = funds.CanSaveWinners,
            TeamSize = funds.TeamSize,
            StartDate = funds.StartDate,
            EndDate = funds.EndDate,
            Funds = [.. funds.Funds.Select(ToResponse)]
        };

    private static SidePrizeFundResponse ToResponse(SidePrizeFundDto fund)
        => new()
        {
            Id = fund.Id,
            Name = fund.Name,
            MinimumAge = fund.MinimumAge,
            MaximumAge = fund.MaximumAge,
            Gender = fund.Gender,
            NebaMoney = fund.NebaMoney,
            Total = fund.Total,
            Contributions =
            [
                .. fund.Contributions.Select(c => new SidePrizeFundContributionResponse
                {
                    SponsorId = c.SponsorId,
                    SponsorName = c.SponsorName,
                    Amount = c.Amount
                })
            ],
            Places = [.. fund.Places.Select(p => new SidePrizeFundPlaceResponse { Place = p.Place, Amount = p.Amount })],
            Winners = [.. fund.Winners.Select(ToResponse)],
            Suggestions = [.. fund.Suggestions.Select(ToResponse)],
            Eligible = [.. fund.Eligible.Select(ToResponse)],
            Undecided = [.. fund.Undecided.Select(ToResponse)]
        };

    private static SidePrizeFundWinnerResponse ToResponse(SidePrizeFundWinnerDto winner)
        => new()
        {
            BowlerId = winner.BowlerId,
            Name = winner.Name,
            Place = winner.Place,
            Amount = winner.Amount,
            IsScholarship = winner.IsScholarship,
            IsEligible = winner.IsEligible
        };

    private static SidePrizeFundBowlerResponse ToResponse(SidePrizeFundBowlerDto bowler)
        => new()
        {
            BowlerId = bowler.BowlerId,
            Name = bowler.Name,
            ResultPlace = bowler.ResultPlace,
            MayTakeScholarship = bowler.MayTakeScholarship,
            StartsAsScholarship = bowler.StartsAsScholarship
        };
}
