using Neba.Api.Reports;

using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Neba.Api.Features.Tournaments.PrizeListReports;

/// <summary>The printed prize list, portrait. Lays out what <see cref="PrizeListContent"/> says.</summary>
internal static class PrizeListDocument
{
    private const string RuleColor = "#BBBBBB";
    private const string Black = "#000000";
    private const string BowlerHeading = "Bowler";
    private const string PrizeHeading = "Prize";

    public static byte[] Generate(TournamentReportHeading heading, DateTimeOffset printedAt, PrizeListContent content)
        => Build(heading, printedAt, content).GeneratePdf();

    internal static IDocument Build(TournamentReportHeading heading, DateTimeOffset printedAt, PrizeListContent content)
        => ReportDocument.Create(
            new ReportHeading(
                heading.TournamentName, Subtitle(heading), heading.Logo, printedAt,
                TopLogo: content.ShowsUsbcIds ? ReportDocument.UsbcLogo : null),
            page => page.Column(column =>
            {
                column.Spacing(9);

                if (content.Facts.Count > 0)
                {
                    column.Item().Element(item => Facts(item, content.Facts));
                }

                column.Item().Element(item => Places(item, content));

                if (content.SidePrizes.Count > 0)
                {
                    column.Item().Element(item =>
                        SidePrizes(item, content, "Side prizes", PrizeHeading, content.SidePrizes));
                }

                foreach (var fund in content.Funds)
                {
                    column.Item().Element(item => SidePrizes(item, content, fund.Heading, "Place", fund.Lines));
                }

                if (content.Places.Concat(content.SidePrizes).Concat(content.Funds.SelectMany(f => f.Lines)).Any(line => line.Smart))
                {
                    column.Item().Text("SMART: paid into the bowler's youth scholarship account.").FontSize(8);
                }
            }));

    // "Prize list, Sample Lanes, October 17 to 18, 2026".
    internal static string Subtitle(TournamentReportHeading heading)
    {
        var (start, end) = (heading.StartDate, heading.EndDate);
        var culture = ReportDocument.Culture;
        var from = start.ToString("MMMM d", culture);

        var dates = $"{from} to {end.Day}, {end.Year}";

        if (start == end)
        {
            dates = $"{from}, {end.Year}";
        }
        else if (start.Year != end.Year)
        {
            dates = $"{from}, {start.Year} to {end.ToString("MMMM d, yyyy", culture)}";
        }
        else if (start.Month != end.Month)
        {
            dates = $"{from} to {end.ToString("MMMM d", culture)}, {end.Year}";
        }

        return heading.BowlingCenterName is null
            ? $"Prize list, {dates}"
            : $"Prize list, {heading.BowlingCenterName}, {dates}";
    }

    private static void Facts(IContainer container, IReadOnlyList<string> facts)
        => container.BorderTop(1.1f).BorderBottom(1.1f).BorderColor(Black).PaddingVertical(4).AlignCenter().Row(row =>
        {
            row.Spacing(21);

            foreach (var fact in facts)
            {
                row.AutoItem().Text(fact);
            }
        });

    private static void Places(IContainer container, PrizeListContent content)
    {
        var usbc = content.ShowsUsbcIds;

        Section(container, "Place prizes", content.Places, columns =>
            {
                columns.ConstantColumn(34);
                columns.RelativeColumn();

                if (usbc)
                {
                    columns.ConstantColumn(72);
                }

                columns.ConstantColumn(60);
                columns.ConstantColumn(40);
                columns.ConstantColumn(128);
            },
            usbc
                ? [("Place", false), (BowlerHeading, false), ("USBC ID", false), ("Total Pins", true), ("Games", true), (PrizeHeading, true)]
                : [("Place", false), (BowlerHeading, false), ("Qualifying", true), ("Points", true), (PrizeHeading, true)],
            line => usbc
                ? [line.Label, line.Name, line.UsbcId ?? string.Empty, line.Score, line.Games, line.Prize]
                : [line.Label, line.Name, line.Score, line.Points, line.Prize]);
    }

    // A side prize fund's table has the same columns, with the place where the prize's name goes.
    private static void SidePrizes(
        IContainer container, PrizeListContent content, string title, string labelHeading,
        IReadOnlyList<PrizeListLine> lines)
    {
        var usbc = content.ShowsUsbcIds;

        Section(container, title, lines, columns =>
            {
                columns.ConstantColumn(150);
                columns.RelativeColumn();

                if (usbc)
                {
                    columns.ConstantColumn(72);
                }

                columns.ConstantColumn(45);
                columns.ConstantColumn(128);
            },
            usbc
                ? [(labelHeading, false), (BowlerHeading, false), ("USBC ID", false), ("Score", true), ("Award", true)]
                : [(labelHeading, false), (BowlerHeading, false), ("Score", true), ("Award", true)],
            line => usbc
                ? [line.Label, line.Name, line.UsbcId ?? string.Empty, line.Score, line.Prize]
                : [line.Label, line.Name, line.Score, line.Prize]);
    }

    private static void Section(
        IContainer container, string title, IReadOnlyList<PrizeListLine> lines,
        Action<TableColumnsDefinitionDescriptor> columns,
        IReadOnlyList<(string Text, bool Right)> headings,
        Func<PrizeListLine, IReadOnlyList<string>> cells)
        => container.Column(section =>
        {
            section.Item().PaddingBottom(2).Text(title).FontSize(11).Bold();
            section.Item().Table(table =>
            {
                table.ColumnsDefinition(columns);

                // Repeats on every page the table runs to.
                table.Header(header => Headings(header, headings));

                Rows(table, lines, headings, cells);
            });
        });

    private static void Headings(TableCellDescriptor header, IReadOnlyList<(string Text, bool Right)> headings)
    {
        foreach (var (text, right) in headings)
        {
            var cell = header.Cell().BorderBottom(1.1f).BorderColor(Black).PaddingBottom(2).PaddingRight(6);
            (right ? cell.AlignRight() : cell).Text(text).FontSize(8.5f).Bold();
        }
    }

    private static void Rows(
        TableDescriptor table, IReadOnlyList<PrizeListLine> lines,
        IReadOnlyList<(string Text, bool Right)> headings,
        Func<PrizeListLine, IReadOnlyList<string>> cells)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            var values = cells(lines[i]);

            for (var column = 0; column < values.Count; column++)
            {
                IContainer cell = table.Cell();

                if (i > 0 && lines[i].StartsGroup)
                {
                    cell = cell.BorderTop(0.75f).BorderColor(RuleColor);
                }

                cell = cell.PaddingVertical(2).PaddingRight(6);
                (headings[column].Right ? cell.AlignRight() : cell).Text(values[column]);
            }
        }
    }
}