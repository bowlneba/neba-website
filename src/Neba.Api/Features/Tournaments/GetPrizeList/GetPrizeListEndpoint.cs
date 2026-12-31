using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.PrizeList;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.GetPrizeList;

internal sealed class GetPrizeListEndpoint(IQueryHandler<GetPrizeListQuery, ErrorOr<PrizeListDto>> queryHandler)
    : Endpoint<GetPrizeListRequest, PrizeListResponse>
{
    public override void Configure()
    {
        Get("{tournamentId}/prize-list");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManagePrizeList.PolicyName);
        PreProcessor<NoStorePreProcessor<GetPrizeListRequest>>();

        Description(description => description
            .WithName("GetPrizeList")
            .WithTags("Admin")
            .Produces<PrizeListResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(GetPrizeListRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new GetPrizeListQuery { TournamentId = new TournamentId(req.TournamentId) }, ct);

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
        await Send.OkAsync(ToResponse(result.Value), ct);
    }

    private static PrizeListResponse ToResponse(PrizeListDto list)
        => new()
        {
            IsOpen = list.IsOpen,
            TournamentType = list.TournamentType,
            TeamSize = list.TeamSize,
            TitleEligible = list.TitleEligible,
            SavedAtUtc = list.SavedAtUtc,
            HighSideCutTotal = list.HighSideCutTotal,
            DefaultTitleEntryCash = list.DefaultTitleEntryCash,
            UnusedEntryAmount = list.UnusedEntryAmount,
            SidePrizes = [.. list.SidePrizes.Select(ToResponse)],
            Suggestions = [.. list.Suggestions.Select(ToResponse)],
            SideCutCandidates =
            [
                .. list.SideCutCandidates.Select(c => new SideCutCandidateResponse
                {
                    BowlerId = c.BowlerId,
                    Total = c.Total,
                    SideCutName = c.SideCutName
                })
            ],
            Bowlers = [.. list.Bowlers.Select(ToResponse)],
            UnusedEntryHolders = [.. list.UnusedEntryHolders.Select(ToResponse)],
            PlacePrizes =
            [
                .. list.PlacePrizes.Select(p => new PlacePrizeResponse
                {
                    Place = p.Place,
                    BowlerId = p.BowlerId,
                    Name = p.Name,
                    QualifyingTotal = p.QualifyingTotal,
                    Points = p.Points,
                    PlaceMoney = p.PlaceMoney,
                    RecordedMoney = p.RecordedMoney,
                    TitleEntryCash = p.TitleEntryCash,
                    ChampionsEntry = p.ChampionsEntry,
                    IsScholarship = p.IsScholarship
                })
            ],
            TitleWinners =
            [
                .. list.TitleWinners.Select(w => new TitleWinnerResponse
                {
                    BowlerId = w.BowlerId,
                    EarlierTitleName = w.EarlierTitleName,
                    EarlierTitleEndDate = w.EarlierTitleEndDate
                })
            ],
            PublicCopy = ToResponse(list.PublicCopy),
            UsbcCopy = ToResponse(list.UsbcCopy)
        };

    private static SidePrizeResponse ToResponse(SidePrizeDto prize)
        => new()
        {
            Kind = prize.Kind,
            BallReason = prize.BallReason,
            BowlerId = prize.BowlerId,
            Amount = prize.Amount,
            IsScholarship = prize.IsScholarship
        };

    private static PrizeBowlerResponse ToResponse(PrizeBowlerDto bowler)
        => new()
        {
            BowlerId = bowler.BowlerId,
            Name = bowler.Name,
            MayTakeScholarship = bowler.MayTakeScholarship,
            QualifyingTotal = bowler.QualifyingTotal,
            IsRemoved = bowler.IsRemoved
        };

    private static SavedPrizeListCopyResponse? ToResponse(SavedCopyDto? copy)
        => copy is null
            ? null
            : new() { ArtifactId = copy.ArtifactId, MadeAtUtc = copy.MadeAtUtc, IsOutOfDate = copy.IsOutOfDate };
}
