using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.Lineage;
using Neba.Api.Features.Tournaments.GetLineage;

namespace Neba.TestFactory.Tournaments;

public static class LineageDtoFactory
{
    internal static LineageDto Create(
        decimal? lineageRate = TournamentLineageFactory.ValidRate,
        decimal? trophyDonation = TournamentLineage.DefaultTrophyDonation,
        int? typedFinalsGames = null,
        LineageGames? games = null,
        LineageFigures? official = null,
        bool officialDiffers = false)
        => new()
        {
            LineageRate = lineageRate,
            TrophyDonation = trophyDonation,
            TypedFinalsGames = typedFinalsGames,
            Games = games ?? LineageGamesFactory.Create(),
            Official = official,
            OfficialDiffers = officialDiffers
        };
}
