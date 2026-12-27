using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.Tournaments.ListSquadScores;

namespace Neba.Website.Server.Tournaments.Detail.Scores;

internal static class SquadScoresMappingExtensions
{
    private const int Par = 200;
    private const int BigBlock = 800;
    private const int Perfect = 300;

    extension(SquadScoresResponse response)
    {
        public SquadScoresViewModel ToViewModel()
        {
            var labels = response.Squads.ToDictionary(s => s.SquadId, s => Label(s.StartsAt));
            return new([.. response.Squads.Select(squad => ToSheet(squad, labels))]);
        }
    }

    private static SquadSheetViewModel ToSheet(SquadStandingsResponse squad, Dictionary<string, string> labels)
    {
        var all = squad.Finished.Concat(squad.DidNotFinish).ToList();
        var count = Math.Max(squad.GamesPerSquad ?? 0, all.Count == 0 ? 0 : all.Max(r => r.Games.Count));
        var high = Enumerable.Range(0, count)
            .Select(i => all.Max(r => i < r.Games.Count ? r.Games[i] : null))
            .ToList();
        var finished = squad.Finished.ToList();

        return new()
        {
            Id = squad.SquadId,
            Label = labels[squad.SquadId],
            Summary = Summary(squad),
            CutScore = squad.CutScore,
            GameCount = count,
            Finished = [.. finished.Select(r => ToRow(r, high, labels))],
            DidNotFinish = [.. squad.DidNotFinish.Select(r => ToRow(r, high, labels))],
            CutAfter = squad.CutScore is null ? -1 : finished.FindLastIndex(r => r.Advances)
        };
    }

    private static ScoreRowViewModel ToRow(
        SquadScoreRowResponse row, List<int?> high, Dictionary<string, string> labels)
    {
        var games = Enumerable.Range(0, high.Count)
            .Select(i => i < row.Games.Count ? row.Games[i] : null)
            .ToList();
        var bowled = games.Count(g => g is not null);
        var difference = row.Total - (Par * bowled);

        // Games 1-3, 4-6 and so on: only a full block counts.
        bool InBigBlock(int index)
        {
            var block = games.Skip(index / 3 * 3).Take(3).ToList();
            return block.Count == 3 && block.TrueForAll(g => g is not null) && block.Sum() >= BigBlock;
        }

        return new()
        {
            BowlerName = row.BowlerName,
            Badge = row is { SideCutAbbreviation: { } abbreviation, SideCutName: { } name, SideCutColor: { } color }
                ? new(abbreviation, name, color)
                : null,
            OverUnder = bowled == 0 ? string.Empty : FormatOverUnder(difference),
            OverUnderCss = difference >= 0 ? "scores__plus" : "scores__minus",
            Games = [.. games.Select((score, i) => new ScoreCellViewModel(
                score,
                score is not null && score == high[i],
                score == Perfect,
                InBigBlock(i)))],
            Total = bowled == 0 ? null : row.Total,
            AdvancedOn = row.AdvancedInSquadId is { } id ? "Advanced on " + labels[id] : null
        };
    }

    private static string FormatOverUnder(int difference)
        => difference switch
        {
            > 0 => "+" + difference.ToString(CultureInfo.InvariantCulture),
            < 0 => "−" + (-difference).ToString(CultureInfo.InvariantCulture),
            _ => "E"
        };

    private static string Label(DateTimeOffset startsAt)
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