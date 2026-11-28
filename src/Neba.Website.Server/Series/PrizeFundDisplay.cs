using Humanizer;

namespace Neba.Website.Server.Series;

/// <summary>Neighboring positions that pay the same; a null amount is not set.</summary>
internal sealed record PrizeLine(int First, int Last, decimal? Amount)
{
    public string Positions => First == Last ? First.ToOrdinal() : First.ToOrdinal() + " to " + Last.ToOrdinal();

    private string Each => First == Last ? string.Empty : " each";

    public string Pays => Amount is { } amount ? SeriesDisplay.Money(amount) + Each : PrizeFundDisplay.NotAnnounced;
}

/// <summary>One column of the prize fund card; no title when the Series has no Finale.</summary>
internal sealed record PrizeColumn(string? Title, IReadOnlyList<PrizeLine> Lines);

/// <summary>Turns saved prize rows into what the page lists.</summary>
internal static class PrizeFundDisplay
{
    public const string NotAnnounced = "TBA";
    public const string SubjectToChange = "Prize fund is subject to change until results are official.";

    /// <summary>Every position from 1 to the highest saved one, split at the finalist cut.</summary>
    public static IReadOnlyList<PrizeColumn> Columns(IReadOnlyList<SeriesPrizeViewModel> prizes, int? finalistCount)
    {
        if (prizes.Count == 0)
        {
            return [];
        }

        var amounts = prizes.ToDictionary(p => p.Position, p => p.Amount);
        var last = amounts.Keys.Max();

        if (finalistCount is not { } count)
        {
            return [new PrizeColumn(null, Lines(amounts, 1, last))];
        }

        List<PrizeColumn> columns = [new("Finale", Lines(amounts, 1, Math.Min(count, last)))];
        if (last > count)
        {
            columns.Add(new("Placement", Lines(amounts, count + 1, last)));
        }

        return columns;
    }

    /// <summary>The sum, or null while a listed position has no amount.</summary>
    public static decimal? Total(IReadOnlyList<SeriesPrizeViewModel> prizes)
        => prizes.Count > 0 && prizes.Count == prizes.Max(p => p.Position) ? prizes.Sum(p => p.Amount) : null;

    /// <summary>The positions with no amount below the highest saved one, "2nd, 4th to 6th"; null when there are none.</summary>
    public static string? Gaps(IReadOnlyList<SeriesPrizeViewModel> prizes)
    {
        var gaps = Columns(prizes, null).SelectMany(c => c.Lines).Where(l => l.Amount is null).Select(l => l.Positions).ToList();

        return gaps.Count > 0 ? string.Join(", ", gaps) : null;
    }

    private static List<PrizeLine> Lines(Dictionary<int, decimal> amounts, int first, int last)
    {
        List<PrizeLine> lines = [];

        for (var position = first; position <= last; position++)
        {
            var amount = amounts.TryGetValue(position, out var value) ? value : (decimal?)null;
            if (lines.Count > 0 && lines[^1].Amount == amount)
            {
                lines[^1] = lines[^1] with { Last = position };
            }
            else
            {
                lines.Add(new PrizeLine(position, position, amount));
            }
        }

        return lines;
    }
}
