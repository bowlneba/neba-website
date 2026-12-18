using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

internal static class TaxPayCountRules
{
    /// <summary>The one gap that keeps a tournament from being final, or null. A Cancelled tournament has none.</summary>
    public static TaxPayCountGap? Gap(TaxPayTournamentFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        return facts switch
        {
            _ when facts.Status == TournamentStatus.Cancelled => null,
            _ when facts.Status == TournamentStatus.Scheduled => TaxPayCountGap.Unfinished,
            // TEMPORARY: remove when registrations move to the website.
            { Entries: null } when facts.Source == TaxPayEntrySource.SoftwareCheckIns => TaxPayCountGap.CountMissing,
            { ResultsRecorded: false } => TaxPayCountGap.NoResults,
            _ => null,
        };
    }

    /// <summary>Entries of Completed and Truncated tournaments.</summary>
    public static int Total(IEnumerable<TaxPayTournamentFacts> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        return facts.Where(f => TournamentEarningsRules.Counts(f.Status)).Sum(f => f.Entries ?? 0);
    }

    public static bool IsFinal(IEnumerable<TaxPayTournamentFacts> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        return facts.All(f => Gap(f) is null);
    }

    public static bool IsMarked(int entryCountWhenSet, int currentTotal)
        => entryCountWhenSet != currentTotal;

    public static bool AnyMarked(IEnumerable<int> countsWhenSet, int currentTotal)
    {
        ArgumentNullException.ThrowIfNull(countsWhenSet);

        return countsWhenSet.Any(count => IsMarked(count, currentTotal));
    }

    /// <summary>Whether marking the year complete needs acknowledging: a count not final, or an amount marked.</summary>
    public static bool HasWarnings(IReadOnlyCollection<TaxPayTournamentFacts> facts, IEnumerable<int> countsWhenSet)
        => !IsFinal(facts) || AnyMarked(countsWhenSet, Total(facts));
}