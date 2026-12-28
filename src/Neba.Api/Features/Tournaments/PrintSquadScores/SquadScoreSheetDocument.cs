using System.Text.RegularExpressions;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Reports;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Neba.Api.Features.Tournaments.PrintSquadScores;

/// <summary>One squad's printed score sheet.</summary>
internal static partial class SquadScoreSheetDocument
{
    private const int Perfect = 300;

    private const string BorderColor = "#555555";
    private const string HeadingFill = "#768892";
    private const string ShadedFill = "#EEF1F2";
    private const string White = "#FFFFFF";
    private const string Black = "#000000";

    public static byte[] Generate(SquadScoreSheetDto sheet)
        => Build(sheet).GeneratePdf();

    internal static IDocument Build(SquadScoreSheetDto sheet)
    {
        var squad = sheet.Standings;
        var games = squad.Finished.Concat(squad.DidNotFinish)
            .Select(row => row.Games.Count)
            .Append(squad.GamesPerSquad ?? 0)
            .Max();
        var finished = squad.Finished.ToList();
        var cutAfter = CutAfter(squad);

        return ReportDocument.Create(
            new ReportHeading(sheet.TournamentName, Subtitle(sheet), sheet.Logo, sheet.PrintedAt),
            content => content.Column(column =>
            {
                column.Item().AlignCenter().Text(text => Summary(text, SummaryLine(squad)));
                column.Item().PaddingTop(6).Table(table =>
                {
                    Columns(table, games);
                    table.Header(header => Heading(header, games));

                    var columns = (uint)(games + 5);

                    for (var i = 0; i < finished.Count; i++)
                    {
                        Row(table, finished[i], (i + 1).ToString(ReportDocument.Culture), games,
                            shaded: i % 2 == 1, sheet.SquadStarts);

                        // Its own row, so the line prints when the last finisher advances too.
                        if (i == cutAfter)
                        {
                            table.Cell().ColumnSpan(columns).Height(3).Background(Colors.Black);
                        }
                    }

                    if (squad.DidNotFinish.Count > 0)
                    {
                        table.Cell().ColumnSpan(columns).Height(22).BorderBottom(2).AlignBottom()
                            .Text("Did not finish").Bold();

                        foreach (var (row, i) in squad.DidNotFinish.Select((row, i) => (row, i)))
                        {
                            Row(table, row, string.Empty, games, shaded: i % 2 == 1, sheet.SquadStarts);
                        }
                    }
                });
            }));
    }

    /// <summary>The cut line goes after this finisher; -1 for no line.</summary>
    internal static int CutAfter(SquadStandingsDto squad)
        => squad.CutScore is null ? -1 : squad.Finished.ToList().FindLastIndex(row => row.Advances);

    internal static string Subtitle(SquadScoreSheetDto sheet)
    {
        var starts = sheet.Standings.StartsAt;
        var time = starts.ToString(starts.Minute == 0 ? "dddd h tt" : "dddd h:mm tt", ReportDocument.Culture);
        string?[] parts = [time, sheet.BowlingCenterName, starts.ToString("MMMM d, yyyy", ReportDocument.Culture), "Scores"];

        return string.Join(" - ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    internal static string SummaryLine(SquadStandingsDto squad)
    {
        var entries = string.Create(
            ReportDocument.Culture, $"{squad.Entries} {(squad.Entries == 1 ? "entry" : "entries")}");

        // With nobody at every game, the calculator lists everyone as finished and sets no spots.
        if (squad.GamesPerSquad is { } needed
            && squad.Finished.Count > 0
            && squad.Finished.All(row => row.Games.Count(game => game is not null) < needed))
        {
            return entries + ". Not every game is in yet.";
        }

        if (squad.Spots is not { } spots)
        {
            return entries;
        }

        var line = string.Create(ReportDocument.Culture, $"{entries}, {spots} {(spots == 1 ? "spot" : "spots")}");

        if (squad.CutScore is not { } cut)
        {
            return line;
        }

        return squad.Advancing is { } advancing && advancing > spots
            ? string.Create(ReportDocument.Culture, $"{line}, {advancing} advance because of a tie at {cut}")
            : string.Create(ReportDocument.Culture, $"{line}, cut at {cut}");
    }

    // The numbers print bold.
    private static void Summary(TextDescriptor text, string line)
    {
        foreach (var part in Numbers().Split(line).Where(part => part.Length > 0))
        {
            var span = text.Span(part);
            if (char.IsAsciiDigit(part[0]))
            {
                span.Bold();
            }
        }
    }

    private static void Columns(TableDescriptor table, int games)
        => table.ColumnsDefinition(columns =>
        {
            columns.ConstantColumn(28);
            columns.RelativeColumn();
            columns.ConstantColumn(32);
            columns.ConstantColumn(40);

            for (var game = 0; game < games; game++)
            {
                columns.ConstantColumn(40);
            }

            columns.ConstantColumn(44);
        });

    private static void Heading(TableCellDescriptor header, int games)
    {
        string[] titles =
        [
            "Pos", "Name", string.Empty, "+/-",
            .. Enumerable.Range(1, games).Select(game => string.Create(ReportDocument.Culture, $"Game {game}")),
            "Total"
        ];

        foreach (var title in titles)
        {
            Box(header.Cell(), HeadingFill).AlignCenter().Text(title).FontSize(9).Bold().FontColor(White);
        }
    }

    private static void Row(
        TableDescriptor table, SquadScoreRowDto row, string position, int games, bool shaded,
        IReadOnlyDictionary<SquadId, DateTimeOffset> squadStarts)
    {
        var fill = shaded ? ShadedFill : White;

        Box(table.Cell(), fill).AlignCenter().Text(position).Bold();
        Box(table.Cell(), fill).Text(text =>
        {
            text.ClampLines(1);
            text.Span(row.BowlerName);

            if (row.AdvancedInSquadId is { } earlier && squadStarts.TryGetValue(earlier, out var starts))
            {
                var label = starts.ToString(starts.Minute == 0 ? "ddd h tt" : "ddd h:mm tt", ReportDocument.Culture);
                text.Span("  Advanced " + label).FontSize(8).FontColor("#444444");
            }
        });
        Box(table.Cell(), row.SideCutColor ?? fill).AlignCenter()
            .Text(row.SideCutAbbreviation ?? string.Empty).FontSize(9).Bold();
        OverUnder(Box(table.Cell(), fill).AlignCenter(), row.OverUnder);

        for (var i = 0; i < games; i++)
        {
            Game(table.Cell(), row, i, fill);
        }

        var total = row.Games.Any(game => game is not null)
            ? row.Total.ToString(ReportDocument.Culture)
            : string.Empty;
        Box(table.Cell(), fill).AlignCenter().Text(total).Bold();
    }

    private static void OverUnder(IContainer cell, int? difference)
    {
        var (value, color) = difference switch
        {
            > 0 => (string.Create(ReportDocument.Culture, $"+{difference}"), "#136C34"),
            < 0 => (string.Create(ReportDocument.Culture, $"\u2212{-difference}"), "#B30709"),
            0 => ("E", Black),
            null => (string.Empty, Black)
        };

        cell.Text(value).Bold().FontColor(color);
    }

    private static void Game(IContainer cell, SquadScoreRowDto row, int index, string fill)
    {
        var score = index < row.Games.Count ? row.Games[index] : null;
        var high = row.HighGames.Contains(index + 1);
        var block = row.BigBlockGames.Contains(index + 1);

        // A 300 stays gold; a big block takes the place of the high game's fill.
        var (background, color) = (score, block, high) switch
        {
            (Perfect, _, _) => ("#E0B454", "#2B1D00"),
            (_, true, _) => ("#5F9E7D", White),
            (_, _, true) => ("#C9E8D8", "#0F3D28"),
            _ => (fill, Black)
        };

        var text = Box(cell, background).AlignCenter()
            .Text(score?.ToString(ReportDocument.Culture) ?? "\u2013")
            .FontColor(color);

        if (score == Perfect || block || high)
        {
            text.Bold();
        }
    }

    private static IContainer Box(IContainer cell, string fill)
        => cell.Border(0.75f).BorderColor(BorderColor).Background(fill)
            .PaddingHorizontal(2).PaddingVertical(1).AlignMiddle();

    [GeneratedRegex(@"(\d+)")]
    private static partial Regex Numbers();
}
