using Neba.Api.Reports;

using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>The printed eliminator, portrait: one list for each round, two across.</summary>
internal static class EliminatorDocument
{
    private const string BorderColor = "#555555";
    private const string HeadingFill = "#768892";
    private const string ShadedFill = "#EEF1F2";
    private const string White = "#FFFFFF";
    private const string CutColor = "#000000";

    private const float SeedWidth = 36;
    private const float ScoreWidth = 54;
    private const float RowHeight = 16;
    private const float BlankRowHeight = 20;

    private static readonly string[] Titles = ["Seed", "Name", "Score"];

    public static byte[] Generate(ReportHeading heading, EliminatorContent content)
        => Build(heading, content).GeneratePdf();

    internal static IDocument Build(ReportHeading heading, EliminatorContent content)
        => ReportDocument.Create(
            heading,
            page => page.Column(column =>
            {
                column.Spacing(14);

                foreach (var pair in content.Sections.Chunk(2))
                {
                    // Whole on one page, unless it is longer than a page.
                    column.Item().PreventPageBreak().Row(row =>
                    {
                        row.Spacing(15);

                        foreach (var section in pair)
                        {
                            row.RelativeItem().Element(item => Section(item, section));
                        }

                        if (pair.Length == 1)
                        {
                            row.RelativeItem();
                        }
                    });
                }
            }),
            footerNote: content.FooterNote);

    private static void Section(IContainer container, EliminatorSection section)
        => container.Column(column =>
        {
            column.Item().PaddingBottom(2).Text(text =>
            {
                text.Span(section.Name).FontSize(11).Bold();
                text.Span("  " + section.Summary).FontSize(9.5f);
            });

            column.Item().Table(table => Rows(table, section));

            if (section.Byes is not null)
            {
                column.Item().PaddingTop(3).Element(item => Byes(item, section.Byes));
            }
        });

    // Down the first column, then down the second.
    private static void Byes(IContainer container, IReadOnlyList<string> names)
        => container.Column(column =>
        {
            column.Item().Text("Bye to round 2").FontSize(9.5f).Bold();

            column.Item().Row(row =>
            {
                row.Spacing(10);

                foreach (var half in names.Chunk((names.Count + 1) / 2))
                {
                    row.RelativeItem().Column(list =>
                    {
                        foreach (var name in half)
                        {
                            list.Item().Text(name).FontSize(9.4f);
                        }
                    });
                }

                // A lone name still takes only the first column.
                if (names.Count == 1)
                {
                    row.RelativeItem();
                }
            });
        });

    private static void Rows(TableDescriptor table, EliminatorSection section)
    {
        table.ColumnsDefinition(columns =>
        {
            columns.ConstantColumn(SeedWidth);
            columns.RelativeColumn();
            columns.ConstantColumn(ScoreWidth);
        });

        table.Header(header =>
        {
            foreach (var title in Titles)
            {
                header.Cell().Border(0.75f).BorderColor(BorderColor).Background(HeadingFill)
                    .PaddingHorizontal(6).PaddingVertical(2)
                    .Text(title).FontSize(9).Bold().FontColor(White);
            }
        });

        var height = section.CutAfter is null ? BlankRowHeight : RowHeight;

        for (var i = 0; i < section.Rows.Count; i++)
        {
            var line = section.Rows[i];
            var fill = i % 2 == 1 ? ShadedFill : White;
            var cut = i == section.CutAfter;

            foreach (var (value, centered) in new[] { (line.Seed, true), (line.Name, false), (line.Score, false) })
            {
                var span = Cell(table, fill, cut, height, centered).Text(value).FontSize(9.75f);

                if (line.Advanced)
                {
                    span.Bold();
                }
            }
        }
    }

    private static IContainer Cell(TableDescriptor table, string fill, bool cut, float height, bool centered)
    {
        IContainer cell = table.Cell().Border(0.75f).BorderColor(BorderColor).Background(fill);

        // The line under those who advanced sits inside the cell's own border.
        if (cut)
        {
            cell = cell.BorderTop(3).BorderColor(CutColor);
        }

        cell = cell.MinHeight(height).PaddingHorizontal(6).AlignMiddle();

        return centered ? cell.AlignCenter() : cell;
    }
}