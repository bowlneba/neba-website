using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments.GetTournament;
using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.RateLimiting;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.GetTournament;

internal sealed class GetTournamentEndpoint(
    IQueryHandler<GetTournamentQuery, ErrorOr<TournamentDetailDto>> queryHandler)
    : Endpoint<GetTournamentRequest, TournamentDetailResponse>
{
    private readonly IQueryHandler<GetTournamentQuery, ErrorOr<TournamentDetailDto>> _queryHandler = queryHandler;

    public override void Configure()
    {
        Get("{id}");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0))
            .RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy));

        AllowAnonymous();

        Description(description => description
            .WithName("GetTournament")
            .WithTags("Public")
            .Produces<TournamentDetailResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status429TooManyRequests)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(GetTournamentRequest req, CancellationToken ct)
    {
        var query = new GetTournamentQuery
        {
            Id = new TournamentId(req.TournamentId),
            CallerIsAuthenticated = User.Identity?.IsAuthenticated == true,
            CallerHasTournamentManagementPermission = User.HasAnyPermission(PermissionCatalog.TournamentManagementPermissions),
            CallerMaySetLanePattern = User.HasAnyPermission([PermissionCatalog.SetLanePattern])
        };
        var result = await _queryHandler.HandleAsync(query, ct);

        if (result.IsError)
        {
            if (result.FirstError.Type == ErrorType.NotFound)
            {
                await Send.NotFoundAsync(ct);
                // Stryker disable once Statement
                return;
            }

            foreach (var error in result.Errors)
            {
                AddError(error.Description);
            }

            await Send.ErrorsAsync(StatusCodes.Status500InternalServerError, ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        var response = new TournamentDetailResponse
        {
            Id = dto.Id.Value.ToString(),
            Name = dto.Name,
            Season = dto.Season,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            StatsEligible = dto.StatsEligible,
            Status = dto.Status,
            MissingFinalsRatio = dto.MissingFinalsRatio,
            TitleEligible = dto.TitleEligible,
            TournamentType = dto.TournamentType,
            EntryFee = dto.EntryFee,
            RegistrationUrl = dto.RegistrationUrl,
            AddedMoney = dto.AddedMoney,
            SponsorMoney = dto.SponsorMoney,
            NebaAddedMoney = dto.NebaAddedMoney,
            Reservations = dto.Reservations,
            EntryCount = dto.EntryCount,
            PatternLengthCategory = dto.PatternLengthCategory,
            PatternRatioCategory = dto.PatternRatioCategory,
            OilPatternRevealDateTime = dto.OilPatternRevealDateTime,
            HasOilPattern = dto.HasOilPattern,
            PreviousTournamentId = dto.PreviousTournamentId?.ToString(),
            LogoUrl = dto.LogoUrl,
            LogoContainer = dto.LogoContainer,
            LogoPath = dto.LogoPath,
            LogoContentType = dto.LogoContentType,
            LogoSizeInBytes = dto.LogoSizeInBytes,
            BowlingCenter = dto.BowlingCenter is null ? null : new TournamentDetailBowlingCenterResponse
            {
                Name = dto.BowlingCenter.Name,
                City = dto.BowlingCenter.City,
                State = dto.BowlingCenter.State,
                CertificationNumber = dto.BowlingCenter.CertificationNumber,
            },
            Sponsors = [.. dto.Sponsors.Select(s => new TournamentDetailSponsorResponse
            {
                Name = s.Name,
                Slug = s.Slug,
                LogoUrl = s.LogoUrl,
                WebsiteUrl = s.WebsiteUrl,
                SponsorId = s.SponsorId.Value.ToString(),
                TitleSponsor = s.TitleSponsor,
                SponsorshipAmount = s.SponsorshipAmount,
                TagPhrase = s.TagPhrase,
            })],
            OilPatterns = [.. dto.OilPatterns.Select(op => new TournamentDetailOilPatternResponse
            {
                OilPatternId = op.OilPatternId.Value.ToString(),
                Name = op.Name,
                Length = op.Length,
                Volume = op.Volume,
                LeftRatio = op.LeftRatio,
                RightRatio = op.RightRatio,
                Rounds = op.TournamentRounds,
                KegelId = op.KegelId,
            })],
            Winners = [.. dto.Winners.Select(w => w.ToDisplayName())],
            TeamSize = dto.TeamSize,
            DefendingChampions = [.. dto.DefendingChampions.Select(team => team.ToResponse())],
            Series = dto.Series?.ToResponse(),
            Results = [.. dto.Results.Select(r => new TournamentResultResponse
            {
                BowlerName = r.BowlerName.ToDisplayName(),
                Place = r.Place,
                PrizeMoney = r.PrizeMoney,
                Points = r.Points,
                SideCutName = r.SideCutName,
                SideCutIndicator = r.SideCutIndicator is { } c
                    ? $"#{c.R:X2}{c.G:X2}{c.B:X2}"
                    : null,
            })],
            SidePrizeFunds = [.. dto.SidePrizeFunds.Select(fund => new TournamentSidePrizeFundResponse
            {
                Name = fund.Name,
                MinimumAge = fund.MinimumAge,
                MaximumAge = fund.MaximumAge,
                Gender = fund.Gender,
                Total = fund.Total,
                Sources = [.. fund.Sources.Select(source => new TournamentSidePrizeFundSourceResponse
                {
                    Name = source.Name,
                    SponsorSlug = source.SponsorSlug,
                    LogoUrl = source.LogoUrl,
                    Amount = source.Amount
                })],
                Places = [.. fund.Places.Select(place => new SidePrizeFundPlaceResponse { Place = place.Place, Amount = place.Amount })],
                Winners = [.. fund.Winners.Select(winner => new TournamentSidePrizeFundWinnerResponse
                {
                    BowlerId = winner.BowlerId,
                    Name = winner.Name,
                    Place = winner.Place,
                    Amount = winner.Amount
                })]
            })],
            Articles = [.. dto.Articles.Select(a => new TournamentDetailArticleResponse
            {
                Title = a.Title,
                Slug = a.Slug,
            })],
        };

        // Stryker disable once Statement
        await Send.OkAsync(response, ct);
    }
}