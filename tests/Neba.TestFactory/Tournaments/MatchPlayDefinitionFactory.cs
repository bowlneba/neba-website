using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class MatchPlayDefinitionFactory
{
    public const short ValidRound = 2;
    public const int ValidWinningScore = 210;
    public const int ValidLosingScore = 190;

    /// <summary>A two-bowler final: 210 wins, 190 loses.</summary>
    internal static MatchPlayDefinition Create(
        IReadOnlyList<TournamentFinalistDefinition>? finalists = null,
        IReadOnlyList<MatchDefinition>? matches = null)
    {
        finalists ??= [Finalist(seed: 1), Finalist(seed: 2)];
        matches ??=
        [
            Match(competitors:
            [
                Competitor(finalists[0].BowlerId, won: true),
                Competitor(finalists[1].BowlerId, scores: [new(1, finalists[1].BowlerId, ValidLosingScore)]),
            ]),
        ];

        return new(finalists, matches);
    }

    /// <summary>Two-bowler finals. A seed fixes the scores; bowler ids are always new.</summary>
    internal static IReadOnlyCollection<MatchPlayDefinition> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var finalists = new[] { Finalist(seed: 1), Finalist(seed: 2) };
            var winning = faker.Random.Int(200, 300);

            return Create(finalists, [Match(competitors:
            [
                Competitor(finalists[0].BowlerId, won: true, scores: [new(1, finalists[0].BowlerId, winning)]),
                Competitor(finalists[1].BowlerId,
                    scores: [new(1, finalists[1].BowlerId, faker.Random.Int(100, winning - 1))]),
            ])]);
        })];
    }

    internal static TournamentFinalistDefinition Finalist(BowlerId? bowlerId = null, int? seed = null)
        => new(bowlerId ?? BowlerId.New(), seed);

    internal static MatchDefinition Match(
        MatchBracketSide? side = null,
        short? round = null,
        short? matchNumber = null,
        short? advancingCount = null,
        IReadOnlyList<MatchCompetitorDefinition>? competitors = null)
        => new(
            side,
            round ?? ValidRound,
            matchNumber ?? 1,
            advancingCount ?? 1,
            competitors ?? [Competitor(won: true), Competitor()]);

    internal static MatchCompetitorDefinition Competitor(
        BowlerId? bowlerId = null,
        bool won = false,
        bool forfeited = false,
        string? forfeitReason = null,
        IReadOnlyList<MatchGameScoreDefinition>? scores = null,
        int? tieBreakerScore = null)
    {
        var bowler = bowlerId ?? BowlerId.New();

        return new(bowler, won, forfeited, forfeitReason, scores ?? [new(1, bowler, ValidWinningScore)], tieBreakerScore);
    }
}