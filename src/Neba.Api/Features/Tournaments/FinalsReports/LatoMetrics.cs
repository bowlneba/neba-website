using System.Text;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>
/// How wide text prints in Lato, the reports' font. QuestPDF cannot be asked, and a bracket has to be placed before
/// it is drawn.
/// </summary>
internal static class LatoMetrics
{
    private const char First = ' ';
    private const int Unknown = 600;

    // Advance widths in thousandths of the size, from space to tilde, read from the fonts QuestPDF ships.
    private static readonly int[] Regular =
    [
        256, 269, 370, 580, 580, 802, 712, 204, 267, 267, 425, 580, 227, 372, 236, 452, 580, 580, 580, 580, 580,
        580, 580, 580, 580, 580, 250, 262, 580, 580, 580, 448, 836, 677, 646, 668, 760, 578, 566, 730, 764, 280,
        422, 662, 514, 928, 764, 800, 600, 800, 626, 542, 590, 736, 677, 1036, 649, 624, 602, 306, 452, 306, 580,
        459, 400, 497, 560, 478, 560, 528, 350, 520, 558, 240, 240, 508, 236, 822, 558, 567, 560, 560, 364, 433,
        358, 558, 516, 786, 498, 516, 452, 301, 250, 301, 580
    ];

    private static readonly int[] Bold =
    [
        243, 281, 396, 580, 580, 820, 724, 212, 274, 274, 425, 580, 234, 373, 238, 466, 580, 580, 580, 580, 580,
        580, 580, 580, 580, 580, 258, 270, 580, 580, 580, 460, 844, 694, 658, 662, 760, 575, 566, 726, 770, 296,
        430, 686, 520, 945, 770, 808, 619, 808, 643, 548, 600, 742, 694, 1051, 670, 648, 606, 314, 466, 314, 580,
        466, 400, 508, 568, 482, 568, 534, 358, 528, 564, 254, 254, 534, 248, 838, 564, 574, 568, 568, 373, 440,
        372, 564, 528, 802, 522, 528, 460, 306, 261, 306, 580
    ];

    /// <summary>Kerning only narrows text, so this is never short.</summary>
    public static float Width(string text, float size, bool bold) => Scale(Units(text, bold), size);

    /// <summary>The width in points at a size of something measured in units.</summary>
    public static float Scale(int units, float size) => units * size / 1000f;

    /// <summary>The width in thousandths of the size.</summary>
    public static int Units(string text, bool bold)
    {
        var widths = bold ? Bold : Regular;
        var total = 0;

        // An accented letter is as wide as the letter under the accent, which decomposing puts first.
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (char.GetUnicodeCategory(character) == System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var index = character - First;
            total += index >= 0 && index < widths.Length ? widths[index] : Unknown;
        }

        return total;
    }
}