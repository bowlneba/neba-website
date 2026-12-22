using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed class GetOilPatternRecordEndpoint(
    IQueryHandler<GetOilPatternRecordQuery, ErrorOr<OilPatternRecordDto>> queryHandler)
    : Endpoint<GetOilPatternRecordRequest, OilPatternRecordResponse>
{
    public override void Configure()
    {
        Get("{oilPatternId}");
        Group<OilPatternsEndpointGroup>();

        Options(options => options
            .WithVersionSet("OilPatterns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewOilPatterns.PolicyName);
        PreProcessor<NoStorePreProcessor<GetOilPatternRecordRequest>>();

        Description(description => description
            .WithName("GetOilPatternRecord")
            .WithTags("Admin")
            .Produces<OilPatternRecordResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetOilPatternRecordRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new GetOilPatternRecordQuery { OilPatternId = new OilPatternId(req.OilPatternId) }, ct);

        if (result.IsError)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new OilPatternRecordResponse
        {
            OilPatternId = dto.Id.Value.ToString(),
            Name = dto.Name,
            Length = dto.Length,
            Volume = dto.Volume,
            LeftRatio = dto.LeftRatio,
            RightRatio = dto.RightRatio,
            KegelId = dto.KegelId,
            LengthCategory = dto.LengthCategory,
            RatioCategory = dto.RatioCategory,
            Version = dto.Version,
            Tournaments = [.. dto.Tournaments.Select(tournament => new OilPatternTournamentResponse
            {
                TournamentId = tournament.Id.Value.ToString(),
                Name = tournament.Name,
                Season = tournament.Season,
                StartDate = tournament.StartDate,
                EndDate = tournament.EndDate
            })]
        }, ct);
    }
}
