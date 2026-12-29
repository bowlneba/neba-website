using Bogus;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class MatchCompetitorFactory
{
    internal static MatchCompetitor Create(
        TournamentFinalistId? finalistId = null,
        bool? won = null,
        bool? forfeited = null,
        string? forfeitReason = null,
        IReadOnlyCollection<MatchGameScoreDefinition>? scores = null,
        int? tieBreakerScore = null)
    {
        var result = MatchCompetitor.Create(
            finalistId ?? TournamentFinalistId.New(),
            won ?? false,
            forfeited ?? false,
            forfeitReason,
            scores ?? [new MatchGameScoreDefinition(
                MatchGameScoreFactory.ValidGameNumber, Neba.Api.Features.Bowlers.Domain.BowlerId.New(), MatchGameScoreFactory.ValidScore)],
            tieBreakerScore);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create match competitor: {result.Errors[0].Description}")
            : result.Value;
    }

    internal static IReadOnlyCollection<MatchCompetitor> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            finalistId: new TournamentFinalistId(Ulid.BogusString(faker)),
            scores: [new MatchGameScoreDefinition(
                1, new Neba.Api.Features.Bowlers.Domain.BowlerId(Ulid.BogusString(faker)), faker.Random.Int(100, 300))]))];
    }
}