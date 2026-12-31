using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.Lineage;

namespace Neba.Api.Features.Tournaments;

/// <summary>A tournament's billed games, with its dates.</summary>
internal sealed record LineageReading(DateOnly StartDate, DateOnly EndDate, LineageGames Games);

/// <summary>Reads a tournament's entries, scores and match play, and works out its lineage games.</summary>
internal sealed class LineageReader(AppDbContext appDbContext, FinalsCutReader cutReader, TimeProvider timeProvider)
{
    // The Masters' second final, as LegacyMatchPlayBuilder numbers it.
    private const int SecondFinalRound = 7;

    private readonly QualifyingFieldReader _fieldReader = new(appDbContext);

    public async Task<ErrorOr<LineageReading>> ReadAsync(
        TournamentId id, int? typedFinalsGames, CancellationToken cancellationToken)
    {
        var found = await _fieldReader.ReadTournamentAsync(id, cancellationToken);
        if (found.IsError)
        {
            return found.Errors;
        }

        var tournament = found.Value;
        if (tournament.Status == TournamentStatus.Cancelled)
        {
            return TournamentLineageErrors.Cancelled;
        }

        var endDate = await appDbContext.Tournaments
            .Where(t => t.Id == id)
            .Select(t => t.EndDate)
            .SingleAsync(cancellationToken);

        var field = await _fieldReader.ReadFieldAsync(tournament, cancellationToken);

        var squads = tournament.Squads
            .Select((squad, i) => new LineageSquadFacts(
                squad.Id, squad.BowlingDateTimeUtc, field.Squads[i].PaidCompetitors, field.Squads[i].Scored))
            .ToList();

        var games = LineageCalculator.Calculate(new LineageFacts(
            tournament.TournamentType,
            tournament.Status,
            tournament.GamesPerSquad,
            squads,
            await ReadFinalsAsync(tournament, field, cancellationToken),
            typedFinalsGames,
            timeProvider.GetUtcNow()));

        return new LineageReading(tournament.StartDate, endDate, games);
    }

    private async Task<LineageFinalsFacts> ReadFinalsAsync(
        QualifyingTournament tournament, QualifyingField field, CancellationToken cancellationToken)
    {
        var matches = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == tournament.Id)
            .SelectMany(t => t.Matches)
            .Select(m => new
            {
                m.BracketSide,
                m.Round,
                Competitors = m.Competitors
                    .Select(c => new { c.TournamentFinalistId, c.Won, c.Forfeited, Games = c.Scores.Count })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var finalists = await appDbContext.Tournaments
            .Where(t => t.Id == tournament.Id)
            .SelectMany(t => t.Finalists)
            .CountAsync(cancellationToken);

        var bowled = matches.SelectMany(m => m.Competitors).Sum(c => c.Games);

        Ulid? Winner(MatchBracketSide? side, int round) => matches
            .Where(m => m.BracketSide == side && m.Round == round)
            .SelectMany(m => m.Competitors)
            .Where(c => c.Won)
            .Select(c => (Ulid?)c.TournamentFinalistId.Value)
            .FirstOrDefault();

        bool decided;
        if (matches.All(m => m.BracketSide is null))
        {
            decided = matches.Any(m => m.Round == 2 && m.Competitors.Any(c => c.Won));
        }
        else
        {
            // Double elimination: the winners bracket winner must lose twice.
            var final = matches
                .Where(m => m.BracketSide == MatchBracketSide.Final)
                .SelectMany(m => m.Competitors)
                .FirstOrDefault(c => c.Won)?.TournamentFinalistId.Value;
            var winnersRound = matches
                .Where(m => m.BracketSide == MatchBracketSide.Winners)
                .Select(m => (int)m.Round)
                .DefaultIfEmpty()
                .Max();

            decided = final is not null
                && (final == Winner(MatchBracketSide.Winners, winnersRound)
                    || Winner(MatchBracketSide.Losers, SecondFinalRound) is not null);
        }

        // A walkover's winner need not bowl.
        var missing = matches.Any(m => m.Competitors.Any(c => !c.Forfeited && c.Games == 0
            && !m.Competitors.All(other => other == c || other.Forfeited)));

        var finalistCount = await FinalistCountAsync(
            tournament, field, [.. matches.Select(m => (m.BracketSide, (int)m.Round))], finalists,
            cancellationToken);

        return new(bowled, decided, missing, finalistCount);
    }

    private async Task<int?> FinalistCountAsync(
        QualifyingTournament tournament, QualifyingField field,
        IReadOnlyList<(MatchBracketSide? Side, int Round)> matches, int finalists,
        CancellationToken cancellationToken)
    {
        // Double elimination is not two games for each one out, so it has no projection, before match play or after.
        if (tournament.TournamentType == TournamentType.Masters || matches.Any(m => m.Side is not null))
        {
            return null;
        }

        // The bracket staff actually drew, once every bye has been seen.
        var size = matches.Count == 0 ? 0 : matches.Max(m => m.Round);
        if (BracketLayout.IsSupportedFieldSize(size) && finalists >= size)
        {
            return size;
        }

        // The cut calculator has no team version.
        if (tournament.TournamentType.TeamSize > 1)
        {
            return null;
        }

        var sideCuts = await _fieldReader.ReadSideCutsAsync(tournament, cancellationToken);
        var cut = await cutReader.ReadAsync(tournament, field, sideCuts, cancellationToken);

        return cut.IsError ? null : cut.Value.Cut.FinalistCount;
    }
}