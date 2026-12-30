using System.Globalization;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Neba.Api.Reports;

/// <summary>Which way a report's page is turned.</summary>
internal enum ReportOrientation
{
    Portrait,
    Landscape,
}

/// <summary>The page, header and footer every printed report shares.</summary>
internal static class ReportDocument
{
    private const float LogoSize = 56;
    private const float LandscapeLogoSize = 42;

    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    public static readonly byte[] NebaLogo = LoadNebaLogo();

    // Once per process, however the first report is made.
    static ReportDocument() => QuestPDF.Settings.License = LicenseType.Community;

    public static IDocument Create(
        ReportHeading heading, Action<IContainer> content, ReportOrientation orientation = ReportOrientation.Portrait,
        string? footerNote = null)
        => Document.Create(document => document.Page(page =>
        {
            var landscape = orientation == ReportOrientation.Landscape;
            var logoSize = landscape ? LandscapeLogoSize : LogoSize;

            page.Size(landscape ? PageSizes.Letter.Landscape() : PageSizes.Letter);
            page.Margin(landscape ? 22 : 36);
            page.DefaultTextStyle(style => style.FontSize(10));

            page.Header().PaddingBottom(8).Row(row =>
            {
                // The tournament logo on the left and NEBA on the right; NEBA alone goes on the left.
                row.ConstantItem(logoSize).Height(logoSize).AlignMiddle().AlignCenter()
                    .Image(heading.Logo ?? NebaLogo).FitArea();
                row.RelativeItem().Column(column =>
                {
                    column.Item().AlignCenter().Text(heading.Title).FontSize(16).Bold();
                    column.Item().AlignCenter().Text(heading.Subtitle).FontSize(11).SemiBold();

                    if (heading.Version is not null)
                    {
                        column.Item().PaddingTop(2).AlignCenter().Row(line =>
                        {
                            line.AutoItem().Border(1.1f).PaddingHorizontal(4)
                                .Text(heading.Version).FontSize(10).Bold();

                            if (heading.VersionDetail is not null)
                            {
                                line.AutoItem().PaddingLeft(5).Text(heading.VersionDetail).FontSize(10);
                            }
                        });
                    }
                });

                var right = row.ConstantItem(logoSize).Height(logoSize);
                if (heading.Logo is not null)
                {
                    right.AlignMiddle().AlignCenter().Image(NebaLogo).FitArea();
                }
            });

            page.Content().Element(content);

            page.Footer().PaddingTop(6).Row(row =>
            {
                row.RelativeItem()
                    .Text($"Printed {heading.PrintedAt.ToString("MMM d, yyyy h:mm tt", Culture)}")
                    .FontSize(8);

                if (footerNote is not null)
                {
                    row.RelativeItem(2).AlignCenter().Text(footerNote).FontSize(8);
                }

                row.RelativeItem().AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(8));
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        }));

    private static byte[] LoadNebaLogo()
    {
        using var stream = typeof(ReportDocument).Assembly
            .GetManifestResourceStream("Neba.Api.Reports.Assets.neba-logo.png")
            ?? throw new InvalidOperationException("The NEBA logo is not in the assembly.");
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);

        return bytes.ToArray();
    }
}