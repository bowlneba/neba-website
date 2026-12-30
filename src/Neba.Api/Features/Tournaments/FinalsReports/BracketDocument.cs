using Neba.Api.Reports;

using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>The printed match play bracket, one landscape page.</summary>
internal static class BracketDocument
{
    // What the page leaves between its heading and footer.
    private const float Width = 746;
    private const float Height = 484;

    // How far a line's baseline sits below the top of its box, as a share of the size.
    private const float Ascent = 0.987f;

    private const string Ink = "#000000";
    private const string NoteColor = "#333333";
    private const string NameColor = "#1f5fbf";
    private const string SeedColor = "#666666";
    private const string WinnerColor = "#1e8a3c";
    private const string LoserColor = "#cc2b2b";
    private const string DecidedColor = "#999999";

    public static byte[] Generate(ReportHeading heading, BracketContent content)
        => Build(heading, content).GeneratePdf();

    internal static IDocument Build(ReportHeading heading, BracketContent content)
    {
        var placement = BracketDrawing.Place(content.Model, Width, Height);

        // Scaling keeps the bracket on one page should a long tournament name wrap the heading.
        return ReportDocument.Create(
            heading,
            page => page.ScaleToFit().Width(Width).Height(Height).Layers(layers =>
            {
                layers.PrimaryLayer().Width(Width).Height(Height);

                foreach (var line in placement.Lines)
                {
                    Draw(layers.Layer().Unconstrained(), line);
                }

                foreach (var text in placement.Texts)
                {
                    Draw(layers.Layer().Unconstrained(), text);
                }
            }),
            orientation: ReportOrientation.Landscape,
            footerNote: content.FooterNote);
    }

    // Every line runs straight across or straight down.
    private static void Draw(IContainer container, BracketLine line)
    {
        var half = line.Thickness / 2;

        container
            .OffsetX(Math.Min(line.X1, line.X2) - half)
            .OffsetY(Math.Min(line.Y1, line.Y2) - half)
            .Width(Math.Abs(line.X2 - line.X1) + line.Thickness)
            .Height(Math.Abs(line.Y2 - line.Y1) + line.Thickness)
            .Background(line.Kind switch
            {
                BracketLineKind.Winner => WinnerColor,
                BracketLineKind.Loser => LoserColor,
                BracketLineKind.Decided => DecidedColor,
                _ => Ink,
            });
    }

    private static void Draw(IContainer container, BracketText text)
    {
        // A little room to spare, taken from the side the text is not anchored to.
        const float Spare = 6;

        var left = text.Align switch
        {
            BracketTextAlign.Right => text.Left - Spare,
            BracketTextAlign.Center => text.Left - (Spare / 2),
            _ => text.Left,
        };

        var box = container
            .OffsetX(left)
            .OffsetY(text.Baseline - (text.Size * Ascent))
            .Width(text.Width + Spare);

        box = text.Align switch
        {
            BracketTextAlign.Right => box.AlignRight(),
            BracketTextAlign.Center => box.AlignCenter(),
            _ => box,
        };

        var color = text.Kind switch
        {
            BracketTextKind.Note => NoteColor,
            BracketTextKind.ChampionLabel => Ink,
            _ => NameColor,
        };

        box.Text(block =>
        {
            block.DefaultTextStyle(style => style.FontSize(text.Size).LineHeight(1).FontColor(color));

            if (text.SeedLength > 0)
            {
                block.Span(text.Text[..text.SeedLength])
                    .FontSize(text.Size * BracketDrawing.SeedScale)
                    .FontColor(SeedColor);
            }

            var span = block.Span(text.Text[text.SeedLength..]);

            if (text.Bold)
            {
                span.Bold();
            }
        });
    }
}
