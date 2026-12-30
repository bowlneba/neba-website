using Neba.Api.Reports;

using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>The printed cut sheet, portrait.</summary>
internal static class CutSheetDocument
{
    private const int Across = 3;
    private const float Gap = 9;

    private const string BorderColor = "#555555";
    private const string RuleColor = "#BBBBBB";
    private const string HeadingFill = "#768892";
    private const string ShadedFill = "#EEF1F2";
    private const string White = "#FFFFFF";
    private const string NoteColor = "#333333";

    public static byte[] Generate(ReportHeading heading, CutSheetContent content)
        => Build(heading, content).GeneratePdf();

    internal static IDocument Build(ReportHeading heading, CutSheetContent content)
        => ReportDocument.Create(heading, page => page.Column(column =>
        {
            column.Spacing(Gap);
            column.Item().Element(item => Totals(item, content.Totals));

            foreach (var squads in content.Squads.Chunk(Across))
            {
                column.Item().Row(row => Columns(row, [.. squads.Select(box => new[] { box })]));
            }

            column.Item().Row(row => Columns(row,
            [
                [.. content.SideCuts],
                content.AtLarge is null ? [] : [content.AtLarge],
                [.. content.Others],
            ]));

            column.Item().Text(content.Key).FontSize(8).FontColor(NoteColor);
        }));

    private static void Totals(IContainer container, IReadOnlyList<CutSheetTotal> totals)
        => container.Border(0.75f).BorderColor(BorderColor).Row(row =>
        {
            for (var i = 0; i < totals.Count; i++)
            {
                var total = totals[i];
                IContainer cell = row.RelativeItem();

                if (i > 0)
                {
                    cell = cell.BorderLeft(0.75f).BorderColor(RuleColor);
                }

                cell.PaddingHorizontal(7).PaddingVertical(3).Column(column =>
                {
                    column.Item().Text(total.Value).FontSize(13).Bold();
                    column.Item().Text(total.Label).FontSize(9);

                    if (total.Note is not null)
                    {
                        column.Item().Text(total.Note).FontSize(8);
                    }
                });
            }
        });

    // Three columns of equal width, each with its boxes one under the other.
    private static void Columns(RowDescriptor row, IReadOnlyList<CutSheetBox[]> columns)
    {
        row.Spacing(Gap);

        for (var i = 0; i < Across; i++)
        {
            var boxes = i < columns.Count ? columns[i] : [];

            row.RelativeItem().Column(column =>
            {
                column.Spacing(Gap);

                foreach (var box in boxes)
                {
                    column.Item().Element(item => Box(item, box));
                }
            });
        }
    }

    // The heading repeats when a long box runs on to the next page.
    private static void Box(IContainer container, CutSheetBox box)
        => container.Border(0.75f).BorderColor(BorderColor).Decoration(decoration =>
        {
            decoration.Before().Background(HeadingFill).PaddingHorizontal(6).PaddingVertical(3).Row(row =>
            {
                row.RelativeItem().Text(box.Title).FontSize(10).Bold().FontColor(White);

                if (box.CutScore is not null)
                {
                    row.AutoItem().PaddingLeft(6).Text(box.CutScore).FontSize(10).Bold().FontColor(White);
                }
            });

            decoration.Content().Column(column =>
            {
                if (box.Facts.Count > 0)
                {
                    IContainer facts = column.Item();

                    if (box.Rows.Count > 0 || box.Body is not null)
                    {
                        facts = facts.BorderBottom(0.75f).BorderColor(BorderColor);
                    }

                    facts.PaddingHorizontal(6).PaddingVertical(3)
                        .Text(string.Join('\n', box.Facts)).FontSize(9);
                }

                for (var i = 0; i < box.Rows.Count; i++)
                {
                    var line = box.Rows[i];

                    column.Item().ShowEntire().Background(i % 2 == 1 ? ShadedFill : White)
                        .PaddingHorizontal(6).PaddingVertical(1.8f).Column(bowler =>
                        {
                            bowler.Item().Row(row =>
                            {
                                row.RelativeItem().Text(line.Name).FontSize(9.4f).ClampLines(1);
                                row.AutoItem().PaddingLeft(6).Text(line.Total).FontSize(9.4f).Bold();
                            });

                            if (line.Note is not null)
                            {
                                bowler.Item().Text(line.Note).FontSize(8).FontColor(NoteColor);
                            }
                        });
                }

                if (box.Body is not null)
                {
                    column.Item().PaddingHorizontal(6).PaddingVertical(10).Text(box.Body).FontSize(9.4f);
                }
            });
        });
}
