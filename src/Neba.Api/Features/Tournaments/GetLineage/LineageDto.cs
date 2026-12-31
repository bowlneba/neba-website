using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.Lineage;

namespace Neba.Api.Features.Tournaments.GetLineage;

internal sealed record LineageDto
{
    public required decimal? LineageRate { get; init; }
    public required decimal? TrophyDonation { get; init; }
    public required int? TypedFinalsGames { get; init; }
    public required LineageGames Games { get; init; }
    public required LineageFigures? Official { get; init; }
    public required bool OfficialDiffers { get; init; }
}
