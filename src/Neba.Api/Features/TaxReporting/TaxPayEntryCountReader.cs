using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// One line per tournament ending in a tax year, with its entry count: distinct (bowler, squad) pairs from squad scores,
/// or for a Baker the paid check-in count copied from the Software. Read fresh on every request; never cached.
/// </summary>
internal sealed class TaxPayEntryCountReader(AppDbContext appDbContext)
{
    public async Task<IReadOnlyList<TaxPayTournamentFacts>> ReadAsync(int year, CancellationToken cancellationToken)
    {
        var window = TaxYear.Window(year);
        var start = window.Start;
        var end = window.End;

        // Copies TaxYearWindow.Contains. Cancelled never shows; Scheduled does, so the page can name it as unfinished.
        var inYear = appDbContext.Tournaments.AsNoTracking()
            .Where(tournament => tournament.EndDate >= start
                && tournament.EndDate < end
                && tournament.Status != TournamentStatus.Cancelled);

        // Command 1: the lines.
        var tournaments = await inYear
            .OrderBy(tournament => tournament.EndDate)
            .ThenBy(tournament => tournament.Name)
            .Select(tournament => new TournamentRow
            {
                Id = tournament.Id,
                Name = tournament.Name,
                EndDate = tournament.EndDate,
                Type = tournament.TournamentType,
                Status = tournament.Status,
                ResultsRecorded = tournament.ResultsRecordedAt != null,
                PaidEntryCount = tournament.PaidEntryCount,
            })
            .ToListAsync(cancellationToken);

        // Command 2: distinct (tournament, squad, bowler) rows first, then count per tournament. Game rows never multiply.
        // A Baker has no squad scores, so it is left out; its count is stored.
        var scored = await inYear
            // Copies TournamentEarningsRules.Counts. Only a Completed or Truncated tournament counts.
            .Where(tournament => (tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)
                && tournament.TournamentType != TournamentType.Baker)
            .SelectMany(tournament => tournament.Squads.Select(squad => new { TournamentId = tournament.Id, SquadId = squad.Id }))
            .Join(
                appDbContext.SquadScores.AsNoTracking(),
                squad => squad.SquadId,
                score => score.SquadId,
                (squad, score) => new { squad.TournamentId, squad.SquadId, score.BowlerId })
            .Distinct()
            .GroupBy(entry => entry.TournamentId)
            .Select(entries => new { TournamentId = entries.Key, Entries = entries.Count() })
            .ToDictionaryAsync(entries => entries.TournamentId, entries => entries.Entries, cancellationToken);

        return [.. tournaments.Select(row => ToFacts(row, scored))];
    }

    private static TaxPayTournamentFacts ToFacts(TournamentRow row, IReadOnlyDictionary<TournamentId, int> scored)
    {
        var isBaker = row.Type == TournamentType.Baker;

        // A tournament that does not count shows 0 entries. A Baker uses the stored count; null stays null so
        // TaxPayCountRules can report CountMissing. Anything else with no score rows has zero.
        int? entries = 0;

        if (TournamentEarningsRules.Counts(row.Status))
        {
            entries = isBaker ? row.PaidEntryCount : scored.GetValueOrDefault(row.Id);
        }

        return new TaxPayTournamentFacts(
            row.Id, row.Name, row.EndDate, row.Type, row.Status, row.ResultsRecorded, entries,
            isBaker ? TaxPayEntrySource.SoftwareCheckIns : TaxPayEntrySource.SquadScores);
    }

    // A query-only shape, a member-init type so EF can project into it (as YearlyEarningsReader's records).
    private sealed record TournamentRow
    {
        public required TournamentId Id { get; init; }
        public required string Name { get; init; }
        public required DateOnly EndDate { get; init; }
        public required TournamentType Type { get; init; }
        public required TournamentStatus Status { get; init; }
        public required bool ResultsRecorded { get; init; }
        public required int? PaidEntryCount { get; init; }
    }
}
