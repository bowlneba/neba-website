using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.Tournaments.ListSquadScores;

namespace Neba.Website.Server.Tournaments.Detail.Scores;

internal static class SquadScoresMappingExtensions
{
    private const int Perfect = 300;

    extension(SquadScoresResponse response)
    {
        public SquadScoresViewModel ToViewModel()
        {
            var labels = response.Squads.ToDictionary(s => s.SquadId, s => Label(s.StartsAt.DateTime));
            return new([.. response.Squads.Select(squad => squad.ToSheet(labels))]);
        }
    }

    extension(SquadStandingsResponse squad)
    {
        /// <summary>One squad, ready to show.</summary>
        /// <param name="labels">
        /// Each squad's label by ID. It must cover the earlier squads a bowler advanced from.
        /// </param>
        public SquadSheetViewModel ToSheet(IReadOnlyDictionary<string, string> labels)
        {
            var all = squad.Finished.Concat(squad.DidNotFinish).ToList();
            var count = Math.Max(squad.GamesPerSquad ?? 0, all.Count == 0 ? 0 : all.Max(r => r.Games.Count));
            var finished = squad.Finished.ToList();

            return new()
            {
                Id = squad.SquadId,
                Label = labels.GetValueOrDefault(squad.SquadId) ?? Label(squad.StartsAt.DateTime),
                Summary = Summary(squad),
                CutScore = squad.CutScore,
                GameCount = count,
                Finished = [.. finished.Select(r => ToRow(r, count, labels))],
                DidNotFinish = [.. squad.DidNotFinish.Select(r => ToRow(r, count, labels))],
                CutAfter = squad.CutScore is null ? -1 : finished.FindLastIndex(r => r.Advances),
                // With nobody at every game, the API lists everyone as finished and sets no spots.
                IsPartlyImported = squad.GamesPerSquad is { } needed
                    && finished.Count > 0
                    && finished.TrueForAll(r => r.Games.Count(g => g is not null) < needed)
            };
        }
    }

    private static ScoreRowViewModel ToRow(
        SquadScoreRowResponse row, int count, IReadOnlyDictionary<string, string> labels)
    {
        var games = Enumerable.Range(0, count)
            .Select(i => i < row.Games.Count ? row.Games[i] : null)
            .ToList();

        return new()
        {
            BowlerName = row.BowlerName,
            Badge = row is { SideCutAbbreviation: { } abbreviation, SideCutName: { } name, SideCutColor: { } color }
                ? new(abbreviation, name, color)
                : null,
            OverUnder = row.OverUnder is { } difference ? FormatOverUnder(difference) : string.Empty,
            OverUnderCss = row.OverUnder >= 0 ? "scores__plus" : "scores__minus",
            Games = [.. games.Select((score, i) => new ScoreCellViewModel(
                score,
                row.HighGames.Contains(i + 1),
                score == Perfect,
                row.BigBlockGames.Contains(i + 1)))],
            Total = games.TrueForAll(g => g is null) ? null : row.Total,
            AdvancedOn = row.AdvancedInSquadId is { } id
                ? "Advanced on " + (labels.GetValueOrDefault(id) ?? "an earlier squad")
                : null
        };
    }

    private static string FormatOverUnder(int difference)
        => difference switch
        {
            > 0 => "+" + difference.ToString(CultureInfo.InvariantCulture),
            < 0 => "−" + (-difference).ToString(CultureInfo.InvariantCulture),
            _ => "E"
        };

    // The staff page has each squad's time on the center's clock, with no offset.
    internal static string Label(DateTime startsAt)
        => startsAt.ToString(startsAt.Minute == 0 ? "ddd h tt" : "ddd h:mm tt", DisplayCulture.English);

    private static SquadSummaryViewModel Summary(SquadStandingsResponse squad)
    {
        var entries = "entry".ToQuantity(squad.Entries, formatProvider: DisplayCulture.English);
        if (squad.Spots is not { } spots)
        {
            return new(entries, null, null);
        }

        var advancing = squad.Advancing is { } count && count > spots && squad.CutScore is not null
            ? count.ToString(DisplayCulture.English) + " advance"
            : null;

        return new(entries, "spot".ToQuantity(spots, formatProvider: DisplayCulture.English), advancing);
    }
}