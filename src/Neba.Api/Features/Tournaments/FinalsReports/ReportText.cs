using System.Globalization;

using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.Api.Reports;

namespace Neba.Api.Features.Tournaments.FinalsReports;

/// <summary>The words and dates the finals reports share.</summary>
internal static class ReportText
{
    private static CultureInfo Culture => ReportDocument.Culture;

    /// <summary>"July 11, 2026", "July 10-11, 2027" or "June 30-July 1, 2027".</summary>
    public static string Dates(DateOnly start, DateOnly end)
    {
        if (start == end)
        {
            return start.ToString("MMMM d, yyyy", Culture);
        }

        if (start.Year != end.Year)
        {
            return start.ToString("MMMM d, yyyy", Culture) + "-" + end.ToString("MMMM d, yyyy", Culture);
        }

        return start.Month == end.Month
            ? string.Create(Culture, $"{start:MMMM d}-{end.Day}, {end.Year}")
            : string.Create(Culture, $"{start:MMMM d}-{end:MMMM d}, {end.Year}");
    }

    /// <summary>The line under the tournament's name.</summary>
    public static string Subtitle(TournamentReportHeading heading, string report)
    {
        string?[] parts = [heading.BowlingCenterName, Dates(heading.StartDate, heading.EndDate), report];

        return string.Join(", ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    /// <summary>"Saturday 9 AM".</summary>
    public static string SquadName(DateTimeOffset starts)
        => starts.ToString(starts.Minute == 0 ? "dddd h tt" : "dddd h:mm tt", Culture);

    /// <summary>"Sat 9 AM", as beside a name.</summary>
    public static string ShortSquadName(DateTimeOffset starts)
        => starts.ToString(starts.Minute == 0 ? "ddd h tt" : "ddd h:mm tt", Culture);

    public static string Count(int count, string singular, string? plural = null)
        => string.Create(Culture, $"{count} {(count == 1 ? singular : plural ?? singular + "s")}");

    public static string Number(int number) => number.ToString(Culture);

    /// <summary>A match score as it prints: "235", "235-40" for a tie, "Forfeit", or nothing.</summary>
    public static string MatchScore(FinalsMatchCompetitor? result, bool tied)
    {
        if (result is null)
        {
            return string.Empty;
        }

        if (result.Forfeited)
        {
            return "Forfeit";
        }

        if (result.Total is not { } total)
        {
            return string.Empty;
        }

        return tied && result.TieBreakerScore is { } rollOff
            ? Number(total) + "-" + Number(rollOff)
            : Number(total);
    }

    public static string RollOffKey(int score, int rollOff)
        => string.Create(Culture, $"{score}-{rollOff} means a score of {score} and {rollOff} in the roll-off");

    /// <summary>The bowler's name, or everyone rolling off for the spot.</summary>
    public static string EntrantName(FinalsEntrant entrant)
        => entrant.Name is { } name
            ? name.ToDisplayName()
            : "Roll-off: " + string.Join(" / ", entrant.RollOff!.Select(tied => tied.ToDisplayName()));
}
