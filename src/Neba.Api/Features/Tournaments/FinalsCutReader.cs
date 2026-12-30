using ErrorOr;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.Api.Features.Tournaments;

/// <summary>A tournament's finals cut, with the names that go with its ids.</summary>
/// <remarks>Carries no age or birth date, since what prints is built from it.</remarks>
internal sealed record FinalsCutReading(
    TournamentType TournamentType,
    DateOnly StartDate,
    FinalsCut Cut,
    IReadOnlyDictionary<Ulid, Name> Names,
    IReadOnlyDictionary<SquadId, DateTimeOffset> SquadStarts,
    IReadOnlyList<string> PoolNames);

/// <summary>Works out a tournament's finals cut from its data, or says why there is none.</summary>
internal sealed class FinalsCutReader(AppDbContext appDbContext)
{
    private readonly QualifyingFieldReader _fieldReader = new(appDbContext);

    public async Task<ErrorOr<FinalsCutReading>> ReadAsync(TournamentId id, CancellationToken cancellationToken)
    {
        var found = await _fieldReader.ReadTournamentAsync(id, cancellationToken);

        if (found.IsError)
        {
            return found.Errors;
        }

        var tournament = found.Value;

        if (tournament.Status == TournamentStatus.Cancelled)
        {
            return TournamentErrors.CancelledHasNoReports;
        }

        var rules = FinalsCutRules.For(tournament.TournamentType, tournament.StartDate);

        if (rules.IsError)
        {
            return rules.Errors;
        }

        var field = await _fieldReader.ReadFieldAsync(tournament, cancellationToken);

        if (field.NameOrder.Count == 0)
        {
            return TournamentErrors.NoEntriesYet;
        }

        if (tournament.SquadCutRatio is not { } squadCutRatio)
        {
            return TournamentErrors.NoSquadCutRatio;
        }

        var standings = SquadCutCalculatorFactory.For(tournament.TournamentType)
            .Calculate(field.Squads, tournament.GamesPerSquad, squadCutRatio);

        // Side cuts that share a priority are one pool.
        var pools = field.SideCuts
            .GroupBy(sideCut => sideCut.Priority)
            .OrderBy(pool => pool.Key)
            .Select(pool => pool.OrderBy(sideCut => sideCut.SideCut.DisplayOrder).ToList())
            .ToList();

        var squads = standings.Select((squad, index) =>
        {
            // Ages count on the day the squad bowls.
            var date = EasternTimeZone.DateOf(tournament.Squads[index].BowlingDateTimeUtc);
            var entrants = field.Squads[index].PaidCompetitors
                .Union(field.Squads[index].Scored.Select(c => c.CompetitorId));

            return new FinalsCutSquad(
                squad,
                [.. entrants.Select(bowler => new FinalsCutEntry(
                    bowler, [.. pools.Select(pool => Fits(pool, field.Bowlers[bowler], date))]))]);
        }).ToList();

        var cut = FinalsCutCalculator.Calculate(
            rules.Value,
            new FinalsCutField(
                squads,
                squadCutRatio,
                tournament.FinalsRatio,
                [.. pools.Select(pool => pool[0].Ratio)],
                field.NameOrder));

        return new FinalsCutReading(
            tournament.TournamentType,
            tournament.StartDate,
            cut,
            field.Bowlers.ToDictionary(b => b.Key, b => b.Value.Name),
            tournament.Squads.ToDictionary(
                s => s.Id, s => TimeZoneInfo.ConvertTime(s.BowlingDateTimeUtc, EasternTimeZone.Instance)),
            [.. pools.Select(pool => string.Join(" / ", pool.Select(sideCut => sideCut.SideCut.Name)))]);
    }

    // Null when nobody in the pool is known to fit and the record cannot rule one of them out.
    private static bool? Fits(List<TournamentSideCut> pool, QualifyingBowler bowler, DateOnly date)
    {
        var matches = pool.ConvertAll(s => s.SideCut.Matches(bowler.Gender, bowler.DateOfBirth, date));

        if (matches.Contains(true))
        {
            return true;
        }

        return matches.Contains(null) ? null : false;
    }
}
