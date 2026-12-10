using System.Globalization;

using Neba.Api.Discord;

namespace Neba.Api.Legacy.Bowlers;

// The staff alert for SSN problems. Names legacy bowler ids and the reason only, never a value.
internal static class LegacyBowlerSsnAlerts
{
    public const string Title = "Bowler SSNs need a person";

    public const string DryRunTitle = "SSN backfill dry run found problems";

    public const string Body =
        "These legacy bowlers' SSNs were not saved on the website; it kept what it had. "
        + "Undecryptable: the Software's value could not be read (if nearly every bowler is listed, check the SSN passphrase). "
        + "NotNineDigits: the value is not nine digits once dashes and spaces are dropped. "
        + "DuplicateOfAnotherBowler: another bowler has the same SSN; check which record is right, and give the wrong one "
        + "its own SSN (blanking it does not remove the website's copy). "
        + "NoWebsiteBowler: the bowler is not on the website yet; the next sync or backfill run picks it up. "
        + "Fix the SSN in the Software. The weekly sync retries every bowler with no SSN on the website; "
        + "for one that has an older SSN there, save that bowler again.";

    /// <summary>The alert for <paramref name="result"/>, or null when it found no problems.</summary>
    public static DiscordAlert? Create(LegacyBowlerSsnImportResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (!result.HasProblems)
        {
            return null;
        }

        var fields = new Dictionary<string, string>();

        foreach (var problem in result.Problems.Keys.Order())
        {
            fields[problem.ToString()] = DiscordFieldFormatter.JoinLines(Lines(result, problem));
        }

        return new DiscordAlert(DiscordAlertSeverity.Warning, result.DryRun ? DryRunTitle : Title, Body, fields);
    }

    /// <summary>One line per legacy bowler with <paramref name="problem"/>; duplicates name the bowler they match.</summary>
    public static IReadOnlyList<string> Lines(LegacyBowlerSsnImportResult result, LegacyBowlerSsnProblem problem)
    {
        ArgumentNullException.ThrowIfNull(result);

        return problem == LegacyBowlerSsnProblem.DuplicateOfAnotherBowler
            ? DuplicateLines(result)
            : ProblemLines(result, problem);
    }

    private static List<string> DuplicateLines(LegacyBowlerSsnImportResult result)
        => [.. result.Duplicates.Select(duplicate => duplicate.HolderLegacyBowlerId is { } holder
            ? string.Create(CultureInfo.InvariantCulture, $"{duplicate.LegacyBowlerId} (matches {holder})")
            : string.Create(CultureInfo.InvariantCulture, $"{duplicate.LegacyBowlerId} (matches a website-only bowler)"))];

    private static List<string> ProblemLines(LegacyBowlerSsnImportResult result, LegacyBowlerSsnProblem problem)
        => result.Problems.TryGetValue(problem, out var ids)
            ? [.. ids.Select(id => id.ToString(CultureInfo.InvariantCulture))]
            : [];
}