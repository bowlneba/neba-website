using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>Whether a tax year is ready to file, and every check that says why not. Readiness never gates viewing.</summary>
internal sealed record TaxYearReadiness
{
    public required int Year { get; init; }

    public required IReadOnlyList<ReadinessCheck> Checks { get; init; }

    public bool IsReady
        => Checks.All(check => check.IsWarning);

    public static TaxYearReadiness Evaluate(TaxYearReadinessFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        List<ReadinessCheck> checks = [];

        if (!facts.HasThreshold)
        {
            checks.Add(new ReadinessCheck { Kind = ReadinessCheckKind.NoThreshold });
        }

        foreach (var tournament in facts.Tournaments.OrderBy(t => t.EndDate).ThenBy(t => t.Name, StringComparer.Ordinal))
        {
            if (tournament.Status == TournamentStatus.Scheduled)
            {
                checks.Add(ForTournament(ReadinessCheckKind.TournamentNotFinished, tournament));
            }
            else if (TournamentEarningsRules.Counts(tournament.Status) && !tournament.ResultsRecorded)
            {
                checks.Add(ForTournament(ReadinessCheckKind.ResultsNotRecorded, tournament));
            }
        }

        checks.AddRange(facts.Series
            .OrderBy(series => series.SeriesName, StringComparer.Ordinal)
            .SelectMany(series => SeriesPayoutSettlement.Check(series, facts.Year)));

        checks.AddRange(facts.SkippedResults
            .GroupBy(row => (row.TournamentId, row.TournamentName))
            .OrderBy(group => group.Key.TournamentName, StringComparer.Ordinal)
            .Select(group => new ReadinessCheck
            {
                Kind = ReadinessCheckKind.SkippedResultRows,
                SubjectId = group.Key.TournamentId.Value.ToString(),
                SubjectName = group.Key.TournamentName,
                Details = [.. group.OrderBy(row => row.LegacyBowlerId).Select(row => new ReadinessDetail
                {
                    LegacyBowlerId = row.LegacyBowlerId,
                    BowlerId = row.Bowler?.BowlerId,
                    BowlerName = row.Bowler?.ListName,
                    Reason = row.Reason,
                    RowCount = row.RowCount,
                    Amount = row.SoftwarePrizeMoney,
                })],
            }));

        if (facts.UnverifiedBowlers.Count > 0)
        {
            checks.Add(new ReadinessCheck
            {
                Kind = ReadinessCheckKind.TinNotVerified,
                Details = [.. facts.UnverifiedBowlers
                    .OrderBy(bowler => bowler.ListName, StringComparer.Ordinal)
                    .Select(bowler => new ReadinessDetail { BowlerId = bowler.BowlerId, BowlerName = bowler.ListName })],
            });
        }

        return new TaxYearReadiness
        {
            Year = facts.Year,
            // OrderBy is stable, so each kind keeps the order above.
            Checks = [.. checks.OrderBy(check => check.Kind.Value)],
        };
    }

    private static ReadinessCheck ForTournament(ReadinessCheckKind kind, ReadinessTournamentFacts tournament)
        => new()
        {
            Kind = kind,
            SubjectId = tournament.Id.Value.ToString(),
            SubjectName = tournament.Name,
            Details = [new ReadinessDetail { Date = tournament.EndDate }],
        };
}