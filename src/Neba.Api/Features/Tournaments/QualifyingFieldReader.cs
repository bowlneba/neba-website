using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.Api.Features.Tournaments;

/// <summary>A tournament's cut settings, with its squads in bowling order.</summary>
internal sealed record QualifyingTournament(
    TournamentId Id,
    TournamentStatus Status,
    TournamentType TournamentType,
    DateOnly StartDate,
    short? GamesPerSquad,
    decimal? SquadCutRatio,
    decimal? FinalsRatio,
    IReadOnlyList<QualifyingSquad> Squads,
    FinalsFormat? FinalsFormat = null);

internal sealed record QualifyingSquad(SquadId Id, DateTimeOffset BowlingDateTimeUtc);

internal sealed record QualifyingBowler(Ulid Id, Name Name, Gender? Gender, DateOnly? DateOfBirth);

/// <summary>One field for each squad, in the tournament's order, and every bowler with a score or a paid entry.</summary>
internal sealed record QualifyingField(
    IReadOnlyList<SquadField> Squads,
    IReadOnlyDictionary<Ulid, QualifyingBowler> Bowlers,
    IReadOnlyList<Ulid> NameOrder,
    IReadOnlyCollection<TournamentSideCut> SideCuts);

/// <summary>A tournament's squads, entries, scores and side cuts, for every use case that works out a cut.</summary>
internal sealed class QualifyingFieldReader(AppDbContext appDbContext)
{
    private const int FirstYearWithOwnSideCuts = 2026;

    public async Task<ErrorOr<QualifyingTournament>> ReadTournamentAsync(
        TournamentId id, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new
            {
                t.Status,
                t.TournamentType,
                t.StartDate,
                t.GamesPerSquad,
                t.SquadCutRatio,
                t.FinalsRatio,
                t.FinalsFormat,
                Squads = t.Squads.Select(s => new { s.Id, s.BowlingDateTimeUtc }).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        return tournament is null
            ? TournamentErrors.TournamentNotFound(id)
            : new QualifyingTournament(
                id,
                tournament.Status,
                tournament.TournamentType,
                tournament.StartDate,
                tournament.GamesPerSquad,
                tournament.SquadCutRatio,
                tournament.FinalsRatio,
                [
                    .. tournament.Squads
                        .OrderBy(s => s.BowlingDateTimeUtc)
                        .Select(s => new QualifyingSquad(s.Id, s.BowlingDateTimeUtc))
                ],
                tournament.FinalsFormat);
    }

    public async Task<QualifyingField> ReadFieldAsync(
        QualifyingTournament tournament, CancellationToken cancellationToken)
    {
        var squadIds = tournament.Squads.Select(s => s.Id).ToList();

        var scores = await appDbContext.SquadScores
            .AsNoTracking()
            // Nothing stops a game number below 1 from being stored, and it has no column.
            .Where(s => squadIds.Contains(s.SquadId) && s.GameNumber > 0)
            .Select(s => new
            {
                s.SquadId,
                s.BowlerId,
                s.Bowler.Name,
                s.Bowler.Gender,
                s.Bowler.DateOfBirth,
                s.GameNumber,
                s.Score
            })
            .ToListAsync(cancellationToken);

        var paid = await appDbContext.Registrations
            .AsNoTracking()
            .Where(r => squadIds.Contains(r.SquadId) && r.Status == RegistrationStatus.Paid)
            .Select(r => new { r.SquadId, r.BowlerId, r.Bowler.Name, r.Bowler.Gender, r.Bowler.DateOfBirth })
            .ToListAsync(cancellationToken);

        var sideCuts = await LoadSideCutsAsync(tournament, cancellationToken);

        var bowlers = scores.Select(s => new QualifyingBowler(s.BowlerId.Value, s.Name, s.Gender, s.DateOfBirth))
            .Concat(paid.Select(p => new QualifyingBowler(p.BowlerId.Value, p.Name, p.Gender, p.DateOfBirth)))
            .DistinctBy(b => b.Id)
            .ToDictionary(b => b.Id);

        // Name order goes into the calculators, which keep it for full ties and for bowlers with no scores.
        IComparer<Ulid> byName = Comparer<Ulid>.Create((x, y) =>
        {
            var (left, right) = (bowlers[x].Name, bowlers[y].Name);
            var last = StringComparer.OrdinalIgnoreCase.Compare(left.LastName, right.LastName);
            return last != 0 ? last : StringComparer.OrdinalIgnoreCase.Compare(left.FirstName, right.FirstName);
        });

        var paidBySquad = paid.ToLookup(p => p.SquadId, p => p.BowlerId.Value);
        var scoresBySquad = scores.ToLookup(s => s.SquadId);

        IReadOnlyList<SquadField> fields =
        [
            .. squadIds.Select(squadId => new SquadField(
                squadId,
                [.. paidBySquad[squadId].Order(byName)],
                [
                    .. scoresBySquad[squadId]
                        .GroupBy(s => s.BowlerId.Value)
                        .OrderBy(g => g.Key, byName)
                        .Select(g => new CompetitorGames(
                            g.Key,
                            [.. g.OrderBy(s => s.GameNumber).Select(s => new GameScore(s.GameNumber, s.Score))]))
                ]))
        ];

        return new QualifyingField(fields, bowlers, [.. bowlers.Keys.Order(byName)], sideCuts);
    }

    // A tournament from before 2026 with none of its own uses its type's starting set. From 2026 on, tournaments were
    // given their own, so none means none.
    private async Task<IReadOnlyCollection<TournamentSideCut>> LoadSideCutsAsync(
        QualifyingTournament tournament, CancellationToken cancellationToken)
    {
        var own = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == tournament.Id)
            .SelectMany(t => t.SideCuts)
            .Include(s => s.SideCut.CriteriaGroups).ThenInclude(g => g.Criteria)
            .ToListAsync(cancellationToken);

        if (own.Count > 0 || tournament.StartDate.Year >= FirstYearWithOwnSideCuts)
        {
            return own;
        }

        var defined = await appDbContext.Set<SideCut>()
            .AsNoTracking()
            .Include(s => s.CriteriaGroups).ThenInclude(g => g.Criteria)
            .ToListAsync(cancellationToken);

        return
        [
            .. StartingSideCuts.Resolve(tournament.TournamentType, defined).Select(setting => TournamentSideCut.Create(
                setting.SideCutId, setting.Priority, setting.Ratio,
                defined.Single(s => s.Id == setting.SideCutId)).Value)
        ];
    }
}
