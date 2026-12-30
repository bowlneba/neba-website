using Neba.Api.Reports;

using QuestPDF;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

using PdfImage = QuestPDF.Infrastructure.Image;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>
/// The sheets two bowlers record a match on: portrait, four to a page, each with a line to cut on. There is no page heading:
/// each sheet is handed out on its own, so each carries the logos.
/// </summary>
internal static class FinalsRecapSheetDocument
{
    private const int ToAPage = 4;

    // A quarter inch clear at the top and bottom.
    private const float EdgeMargin = 18;
    private const float SideMargin = 36;
    private const float SheetHeight = 189;
    private const float LogoSize = 30;

    private const string HeadingFill = "#768892";
    private const string Ink = "#000000";
    private const string White = "#FFFFFF";
    private const string CutLineColor = "#777777";
    private const string WaitColor = "#333333";

    static FinalsRecapSheetDocument() => Settings.License = LicenseType.Community;

    public static byte[] Generate(
        string tournamentName, byte[]? tournamentLogo, IReadOnlyList<RecapSheet> sheets, int games)
        => Build(tournamentName, tournamentLogo, sheets, games).GeneratePdf();

    /// <summary>Lays the sheets out, four to a page.</summary>
    /// <param name="tournamentName">Printed at the top of each sheet.</param>
    /// <param name="tournamentLogo">The tournament's logo; null when it has none.</param>
    /// <param name="sheets">One round's sheets.</param>
    /// <param name="games">Games in a match: 1, or 2 with a total, as the Tournament of Champions bowls.</param>
    internal static IDocument Build(
        string tournamentName, byte[]? tournamentLogo, IReadOnlyList<RecapSheet> sheets, int games)
    {
        // Loaded once, so the file holds one copy of each logo however many sheets there are.
        // The tournament logo goes on the left and NEBA on the right; NEBA alone goes on the left.
        var neba = PdfImage.FromBinaryData(ReportDocument.NebaLogo);
        var left = tournamentLogo is null ? neba : PdfImage.FromBinaryData(tournamentLogo);
        var right = tournamentLogo is null ? null : neba;

        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.Letter);
            page.MarginVertical(EdgeMargin);
            page.MarginHorizontal(SideMargin);
            page.DefaultTextStyle(style => style.FontSize(10));

            page.Content().Column(column =>
            {
                for (var i = 0; i < sheets.Count; i++)
                {
                    var (sheet, first) = (sheets[i], i % ToAPage == 0);

                    column.Item().ShowEntire().Height(SheetHeight).Layers(layers =>
                    {
                        layers.PrimaryLayer().AlignMiddle()
                            .Element(item => Sheet(item, tournamentName, (left, right), sheet, games));

                        if (!first)
                        {
                            layers.Layer().LineHorizontal(0.75f).LineColor(CutLineColor).LineDashPattern([4f, 3f]);
                        }
                    });
                }
            });
        }));
    }

    private static void Sheet(
        IContainer container,
        string tournamentName,
        (PdfImage Left, PdfImage? Right) logos,
        RecapSheet sheet,
        int games)
    {
        var twoGames = games == 2;
        IReadOnlyList<string> scores = twoGames ? ["Game 1", "Game 2", "Total"] : ["Score"];

        container.Column(column =>
        {
            column.Item().PaddingBottom(5).Row(row =>
            {
                row.ConstantItem(LogoSize).Height(LogoSize).AlignMiddle().AlignCenter().Image(logos.Left).FitArea();
                row.RelativeItem().PaddingLeft(8).AlignMiddle().Text(tournamentName).FontSize(13.5f).Bold();
                row.AutoItem().AlignMiddle().Text(sheet.Label).FontSize(12).Bold();

                if (logos.Right is not null)
                {
                    row.ConstantItem(LogoSize + 8).PaddingLeft(8).Height(LogoSize)
                        .AlignMiddle().AlignCenter().Image(logos.Right).FitArea();
                }
            });

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(39);
                    columns.ConstantColumn(48);
                    columns.RelativeColumn();

                    foreach (var _ in scores)
                    {
                        columns.ConstantColumn(twoGames ? 46.5f : 72);
                    }

                    columns.ConstantColumn(39);
                    columns.ConstantColumn(39);
                    columns.ConstantColumn(58);
                });

                foreach (var title in (string[])["Seed", "Lane", "Name", .. scores])
                {
                    Title(table.Cell(), title);
                }

                Title(table.Cell().ColumnSpan(2), "Rerack");
                Title(table.Cell(), "Initials");

                foreach (var line in new[] { sheet.Top, sheet.Bottom })
                {
                    var seed = Cell(table.Cell()).AlignMiddle().AlignCenter().Text(line.Seed).FontSize(12.75f);
                    seed.Bold();
                    Cell(table.Cell());

                    if (line.IsKnown)
                    {
                        Cell(table.Cell()).AlignMiddle().Text(line.Name).FontSize(12.75f);
                    }
                    else
                    {
                        // At the top, leaving room to write the name under it.
                        Cell(table.Cell()).PaddingTop(3).Text(line.Name).FontSize(9.4f).FontColor(WaitColor);
                    }

                    // The scores, the two rerack boxes and the initials are all left blank.
                    for (var i = 0; i < scores.Count + 3; i++)
                    {
                        Cell(table.Cell());
                    }
                }
            });

            if (sheet.HasNextLine)
            {
                column.Item().PaddingTop(8).Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(11));
                    text.Span("Winner to Lanes ________ and Loser turns in sheet");
                });
            }
        });
    }

    private static void Title(IContainer container, string title)
        => container.Border(0.75f).BorderColor(Ink).Background(HeadingFill).PaddingHorizontal(5).PaddingVertical(2)
            .Text(title).FontSize(9).Bold().FontColor(White);

    private static IContainer Cell(IContainer container)
        => container.Border(0.75f).BorderColor(Ink).Height(39).PaddingHorizontal(6);
}