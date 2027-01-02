using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.Lineage;
using Neba.ServiceDefaults.Time;

namespace Neba.Api.Features.Tournaments.LineageReports;

/// <summary>Builds the printed statement, for both the estimate and the official copy.</summary>
internal static class LineageSheetBuilder
{
    /// <summary>The live figures: the saved amounts, marked an estimate while any game is projected.</summary>
    public static LineageSheet ForPrint(
        TournamentReportHeading heading, LineageGames games, TournamentLineage? saved, bool includeSquads,
        DateTimeOffset printedAt)
        => Build(
            heading, games, saved?.LineageRate,
            saved is null ? TournamentLineage.DefaultTrophyDonation : saved.TrophyDonation,
            includeSquads, isEstimate: !games.IsFinal, printedAt);

    public static LineageSheet Build(
        TournamentReportHeading heading, LineageGames games, decimal? rate, decimal? donation,
        bool includeSquads, bool isEstimate, DateTimeOffset printedAt)
        => new()
        {
            TournamentName = heading.TournamentName,
            BowlingCenterName = heading.BowlingCenterName,
            StartDate = heading.StartDate,
            EndDate = heading.EndDate,
            Logo = heading.Logo,
            PrintedAt = printedAt,
            IsEstimate = isEstimate,
            Entries = games.Entries,
            Teams = games.Teams,
            GamesPerSquad = games.GamesPerSquad,
            GamesNotFinished = games.GamesNotFinished,
            QualifyingGames = games.QualifyingGames,
            FinalsGames = games.FinalsGames,
            FinalistCount = games.FinalistCount,
            Rate = rate,
            TrophyDonation = donation,
            Squads = includeSquads
                ?
                [
                    .. games.Squads.Select(q => new LineageSheetSquad(
                        NebaTime.ToEastern(q.StartsAtUtc), q.Entries, q.GamesPerSquad,
                        q.GamesNotFinished, q.Games, isEstimate && q.Source == LineageSource.Projected))
                ]
                : []
        };
}