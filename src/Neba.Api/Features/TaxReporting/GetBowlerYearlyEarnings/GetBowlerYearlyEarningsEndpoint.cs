using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;

internal sealed class GetBowlerYearlyEarningsEndpoint(
    IQueryHandler<GetBowlerYearlyEarningsQuery, ErrorOr<BowlerYearlyEarningsDto>> queryHandler)
    : Endpoint<GetBowlerYearlyEarningsRequest, BowlerYearlyEarningsResponse>
{
    public override void Configure()
    {
        Get("{year}/earnings/{bowlerId}");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetBowlerYearlyEarningsRequest>>();

        Description(description => description
            .WithName("GetBowlerYearlyEarnings")
            .WithTags("Admin")
            .Produces<BowlerYearlyEarningsResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetBowlerYearlyEarningsRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new GetBowlerYearlyEarningsQuery { Year = req.Year, BowlerId = new BowlerId(req.BowlerId) }, ct);

        if (result.IsError)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new BowlerYearlyEarningsResponse
        {
            BowlerId = dto.BowlerId.Value.ToString(),
            BowlerName = dto.Name.ToLegalName(),
            Year = dto.Year,
            CanTakeScholarship = dto.CanTakeScholarship,
            TournamentEarnings = [.. dto.Tournaments.Select(tournament => new TournamentEarningResponse
            {
                TournamentId = tournament.TournamentId.Value.ToString(),
                TournamentName = tournament.TournamentName,
                EndDate = tournament.EndDate,
                Place = tournament.Place,
                Amount = tournament.Amount,
                IsScholarship = tournament.IsScholarship
            })],
            SeriesPayoutEarnings = [.. dto.SeriesPayouts.Select(payout => new SeriesPayoutEarningResponse
            {
                SeriesId = payout.SeriesId.Value.ToString(),
                SeriesName = payout.SeriesName,
                PayoutDate = payout.PayoutDate,
                Position = payout.Position,
                Amount = payout.Amount
            })],
            SidePrizeEarnings = [.. dto.SidePrizes.Select(prize => new SidePrizeEarningResponse
            {
                TournamentId = prize.TournamentId.Value.ToString(),
                TournamentName = prize.TournamentName,
                EndDate = prize.EndDate,
                Kind = prize.Kind,
                Amount = prize.Amount,
                IsScholarship = prize.IsScholarship
            })],
            SideFundEarnings = [.. dto.SideFundEarnings.Select(win => new SideFundEarningResponse
            {
                TournamentId = win.TournamentId.Value.ToString(),
                TournamentName = win.TournamentName,
                EndDate = win.EndDate,
                FundName = win.FundName,
                Amount = win.Amount,
                IsScholarship = win.IsScholarship
            })]
        }, ct);
    }
}