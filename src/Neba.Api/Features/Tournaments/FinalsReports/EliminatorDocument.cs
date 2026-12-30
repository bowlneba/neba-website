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

            column.Item().Table(table =>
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

                for (var i = 0; i < section.Rows.Count; i++)
                {
                    var line = section.Rows[i];
                    var shaded = i % 2 == 1;
                    var cut = i == section.CutAfter;
                    var height = section.CutAfter is null ? BlankRowHeight : RowHeight;

                    foreach (var (value, centered) in new[] { (line.Seed, true), (line.Name, false), (line.Score, false) })
                    {
                        IContainer cell = table.Cell().Border(0.75f).BorderColor(BorderColor)
                            .Background(shaded ? ShadedFill : White);

                        // The line under those who advanced sits inside the cell's own border.
                        if (cut)
                        {
                            cell = cell.BorderTop(3).BorderColor(CutColor);
                        }

                        cell = cell.MinHeight(height).PaddingHorizontal(6).AlignMiddle();

                        if (centered)
                        {
                            cell = cell.AlignCenter();
                        }

                        var span = cell.Text(value).FontSize(9.75f);

                        if (line.Advanced)
                        {
                            span.Bold();
                        }
                    }
                }
            });

            if (section.Byes is not null)
            {
                column.Item().PaddingTop(3).Text(section.Byes).FontSize(9.4f);
            }
        });
}
