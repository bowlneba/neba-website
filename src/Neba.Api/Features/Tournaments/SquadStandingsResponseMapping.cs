using Neba.Api.Contracts.Tournaments.ListSquadScores;

namespace Neba.Api.Features.Tournaments;

internal static class SquadStandingsResponseMapping
{
    extension(SquadStandingsDto squad)
    {
        public SquadStandingsResponse ToResponse()
            => new()
            {
                SquadId = squad.SquadId.Value.ToString(),
                StartsAt = squad.StartsAt,
                GamesPerSquad = squad.GamesPerSquad,
                Entries = squad.Entries,
                Spots = squad.Spots,
                Advancing = squad.Advancing,
                CutScore = squad.CutScore,
                Finished = [.. squad.Finished.Select(row => row.ToResponse())],
                DidNotFinish = [.. squad.DidNotFinish.Select(row => row.ToResponse())],
                IsPartlyImported = squad.IsPartlyImported,
                RowsAboveCut = squad.RowsAboveCut
            };
    }

    extension(SquadScoreRowDto row)
    {
        public SquadScoreRowResponse ToResponse()
            => new()
            {
                BowlerName = row.BowlerName,
                SideCutAbbreviation = row.SideCutAbbreviation,
                SideCutName = row.SideCutName,
                SideCutColor = row.SideCutColor,
                Games = row.Games,
                Total = row.Total,
                Advances = row.Advances,
                AdvancedInSquadId = row.AdvancedInSquadId?.Value.ToString(),
                OverUnder = row.OverUnder,
                HighGames = row.HighGames,
                BigBlockGames = row.BigBlockGames
            };
    }
}