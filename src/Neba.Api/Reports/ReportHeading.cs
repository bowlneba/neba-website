namespace Neba.Api.Reports;

/// <summary>What every printed report shows at the top and bottom of each page.</summary>
/// <param name="Title">The first line, usually the tournament's name.</param>
/// <param name="Subtitle">The line under it.</param>
/// <param name="Logo">PNG bytes of the tournament's logo; null prints the NEBA logo alone.</param>
/// <param name="PrintedAt">When the report was made, on Eastern time.</param>
/// <param name="Version">A third line in a box, such as "Projected"; null prints none.</param>
/// <param name="VersionDetail">Words after the box.</param>
/// <param name="TopLogo">PNG bytes printed centered above the title; null prints none.</param>
internal sealed record ReportHeading(
    string Title,
    string Subtitle,
    byte[]? Logo,
    DateTimeOffset PrintedAt,
    string? Version = null,
    string? VersionDetail = null,
    byte[]? TopLogo = null);