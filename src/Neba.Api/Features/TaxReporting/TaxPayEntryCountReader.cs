using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// One line per tournament ending in a tax year, with its entry count: one per paid registration. Read fresh on every
/// request; never cached.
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
            })
            .ToListAsync(cancellationToken);

        // Command 2: paid registrations per tournament. A bowler has one registration per squad, so rows are not repeated.
        var paid = await inYear
            // Copies TournamentEarningsRules.Counts. Only a Completed or Truncated tournament counts.
            .Where(tournament => tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)
            .SelectMany(tournament => tournament.Squads.Select(squad => new { TournamentId = tournament.Id, SquadId = squad.Id }))
            .Join(
                appDbContext.Registrations.AsNoTracking()
                    .Where(registration => registration.Status == RegistrationStatus.Paid),
                squad => squad.SquadId,
                registration => registration.SquadId,
                (squad, registration) => squad.TournamentId)
            .GroupBy(tournamentId => tournamentId)
            .Select(registrations => new { TournamentId = registrations.Key, Bowlers = registrations.Count() })
            .ToDictionaryAsync(row => row.TournamentId, row => row.Bowlers, cancellationToken);

        return [.. tournaments.Select(row => ToFacts(row, paid))];
    }

    // An entry is one paid bowler in one squad, so a Baker team is five. Never divided by team size.
    private static TaxPayTournamentFacts ToFacts(TournamentRow row, IReadOnlyDictionary<TournamentId, int> paid)
        => new(
            row.Id, row.Name, row.EndDate, row.Type, row.Status, row.ResultsRecorded,
            paid.GetValueOrDefault(row.Id),
            TaxPayEntrySource.Registrations);

    // A query-only shape, a member-init type so EF can project into it (as YearlyEarningsReader's records).
    private sealed record TournamentRow
    {
        public required TournamentId Id { get; init; }
        public required string Name { get; init; }
        public required DateOnly EndDate { get; init; }
        public required TournamentType Type { get; init; }
        public required TournamentStatus Status { get; init; }
        public required bool ResultsRecorded { get; init; }
    }
}