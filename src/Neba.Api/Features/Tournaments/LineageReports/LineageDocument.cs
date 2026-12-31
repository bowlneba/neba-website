using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Reports;

using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Neba.Api.Features.Tournaments.LineageReports;

/// <summary>The printed lineage statement.</summary>
internal static class LineageDocument
{
    private const string Unknown = "\u2013";

    public static byte[] Generate(LineageSheet sheet) => Build(sheet).GeneratePdf();

    internal static IDocument Build(LineageSheet sheet)
        => ReportDocument.Create(
            new ReportHeading(
                sheet.TournamentName, Subtitle(sheet), sheet.Logo, sheet.PrintedAt,
                Version: sheet.IsEstimate ? "Estimate" : null),
            content => content.Column(column =>
            {
                column.Item().AlignCenter().Width(320).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.ConstantColumn(110);
                    });

                    foreach (var (label, value, bold) in Lines(sheet))
                    {
                        var name = table.Cell().BorderBottom(0.5f).PaddingVertical(3).Text(label);
                        var amount = table.Cell().BorderBottom(0.5f).PaddingVertical(3).AlignRight().Text(value);
                        if (bold)
                        {
                            name.Bold();
                            amount.Bold();
                        }
                    }
                });

                if (sheet.Squads.Count > 0)
                {
                    column.Item().PaddingTop(16).Element(container => SquadTable(container, sheet.Squads));
                }
            }));

    internal static string Subtitle(LineageSheet sheet)
    {
        var culture = ReportDocument.Culture;
        var dates = sheet.StartDate == sheet.EndDate
            ? sheet.EndDate.ToString("MMMM d, yyyy", culture)
            : $"{sheet.StartDate.ToString("MMMM d", culture)} - {sheet.EndDate.ToString("MMMM d, yyyy", culture)}";
        string?[] parts = [sheet.BowlingCenterName, dates, "Lineage Statement"];

        return string.Join(" - ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    // Unknown figures print as a dash, and money waits for a rate.
    internal static IReadOnlyList<(string Label, string Value, bool Bold)> Lines(LineageSheet sheet)
    {
        static string Count(int? value) => value?.ToString("N0", ReportDocument.Culture) ?? Unknown;
        static string Money(decimal? value) => value?.ToString("C2", ReportDocument.Culture) ?? Unknown;

        var total = sheet.QualifyingGames + sheet.FinalsGames;
        decimal? lineage = total is { } games && sheet.Rate is { } rate
            ? LineageFigures.AmountFor(games, rate)
            : null;
        decimal? owed = lineage is { } amount ? LineageFigures.Owed(amount, sheet.TrophyDonation) : null;

        var projected = sheet.IsEstimate ? "projected, " : "";
        // Humanizer is for the UI project only. A projected field is never one bowler.
        var finalsLabel = sheet.FinalistCount is { } finalists
            ? $"Finals games ({projected}{finalists} finalists)"
            : "Finals games";

        List<(string, string, bool)> lines =
        [
            ("Entries", Count(sheet.Entries), false),
            ("Qualifying games per squad", Count(sheet.GamesPerSquad), false),
            ("Less games not finished", Count(sheet.GamesNotFinished), false),
            ("Qualifying games", Count(sheet.QualifyingGames), false),
            (finalsLabel, Count(sheet.FinalsGames), false),
            ("Total games", Count(total), true),
            ("Lineage rate", Money(sheet.Rate), false),
            ("Lineage", Money(lineage), false),
            ("Less trophy donation", Money(sheet.TrophyDonation), false),
            ("Total to center", Money(owed), true)
        ];

        if (sheet.Teams is { } teams)
        {
            lines.Insert(1, ("Teams", Count(teams), false));
        }

        return lines;
    }

    private static void SquadTable(IContainer container, IReadOnlyList<LineageSheetSquad> squads)
        => container.Column(column =>
        {
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    for (var i = 0; i < 4; i++)
                    {
                        columns.RelativeColumn();
                    }
                });

                foreach (var title in (string[])["Squad", "Entries", "Games per squad", "Not finished", "Games"])
                {
                    table.Cell().BorderBottom(1).PaddingVertical(2).Text(title).Bold();
                }

                foreach (var squad in squads)
                {
                    string[] cells =
                    [
                        squad.StartsAt.ToString("ddd h:mm tt", ReportDocument.Culture),
                        squad.Entries.ToString("N0", ReportDocument.Culture),
                        squad.GamesPerSquad?.ToString("N0", ReportDocument.Culture) ?? Unknown,
                        squad.GamesNotFinished.ToString("N0", ReportDocument.Culture),
                        (squad.Games?.ToString("N0", ReportDocument.Culture) ?? Unknown)
                            + (squad.IsProjected ? " *" : "")
                    ];

                    foreach (var cell in cells)
                    {
                        table.Cell().BorderBottom(0.5f).PaddingVertical(2).Text(cell);
                    }
                }
            });

            if (squads.Any(q => q.IsProjected))
            {
                column.Item().PaddingTop(4).Text("* Projected");
            }
        });
}
