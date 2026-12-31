using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Tournaments.Lineage;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.GetLineage;

internal sealed class GetLineageEndpoint(IQueryHandler<GetLineageQuery, ErrorOr<LineageDto>> queryHandler)
    : Endpoint<GetLineageRequest, LineageResponse>
{
    public override void Configure()
    {
        Get("{tournamentId}/lineage");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ManageLineage.PolicyName);
        PreProcessor<NoStorePreProcessor<GetLineageRequest>>();

        Description(description => description
            .WithName("GetLineage")
            .WithTags("Admin")
            .Produces<LineageResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status500InternalServerError));
    }

    public override async Task HandleAsync(GetLineageRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new GetLineageQuery { TournamentId = new TournamentId(req.TournamentId) }, ct);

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
        await Send.OkAsync(ToResponse(result.Value), ct);
    }

    private static LineageResponse ToResponse(LineageDto dto)
    {
        var games = dto.Games;
        decimal? lineage = games.TotalGames is { } total && dto.LineageRate is { } rate
            ? LineageFigures.AmountFor(total, rate)
            : null;

        return new()
        {
            LineageRate = dto.LineageRate,
            TrophyDonation = dto.TrophyDonation,
            TypedFinalsGames = dto.TypedFinalsGames,
            Entries = games.Entries,
            Teams = games.Teams,
            GamesPerSquad = games.GamesPerSquad,
            GamesNotFinished = games.GamesNotFinished,
            QualifyingGames = games.QualifyingGames,
            FinalsGames = games.FinalsGames,
            TotalGames = games.TotalGames,
            FinalsSource = games.FinalsSource.ToString(),
            FinalistCount = games.FinalistCount,
            CanTypeFinalsGames = games.CanTypeFinalsGames,
            IsFinal = games.IsFinal,
            Lineage = lineage,
            AmountOwed = lineage is { } amount ? LineageFigures.Owed(amount, dto.TrophyDonation) : null,
            Squads =
            [
                .. games.Squads.Select(q => new LineageSquadResponse
                {
                    SquadId = q.SquadId.ToString(),
                    StartsAt = TimeZoneInfo.ConvertTime(q.StartsAtUtc, EasternTimeZone.Instance),
                    Entries = q.Entries,
                    GamesPerSquad = q.GamesPerSquad,
                    GamesNotFinished = q.GamesNotFinished,
                    Games = q.Games,
                    Source = q.Source.ToString()
                })
            ],
            Official = dto.Official is { } official ? ToResponse(official) : null,
            OfficialDiffers = dto.OfficialDiffers
        };
    }

    private static OfficialLineageResponse ToResponse(LineageFigures figures)
        => new()
        {
            Entries = figures.Entries,
            GamesPerSquad = figures.GamesPerSquad,
            GamesNotFinished = figures.GamesNotFinished,
            QualifyingGames = figures.QualifyingGames,
            FinalsGames = figures.FinalsGames,
            TotalGames = figures.TotalGames,
            Rate = figures.Rate,
            TrophyDonation = figures.TrophyDonation,
            Lineage = figures.Lineage,
            AmountOwed = figures.AmountOwed,
            IncludesProjection = figures.IncludesProjection,
            MadeAtUtc = figures.MadeAtUtc,
            ArtifactId = figures.ArtifactId?.ToString()
        };
}
